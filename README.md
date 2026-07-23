# Procemmex Industrial

Backend industrial en C# y .NET 8 para relacionar la producción de Kepware OPC UA con órdenes de Global Shop ERP. SQL Server es privado; operadores, dashboards y clientes sólo se comunican con la API.

## Arquitectura

- `Procemmex.Domain`: entidades, estados y reglas de cantidades.
- `Procemmex.Application`: casos de uso, importación, producción, paros y reportes.
- `Procemmex.Infrastructure`: EF Core/SQL Server, CSV/XLSX/API/SQL y cliente OPC UA.
- `Procemmex.Api`: REST, Swagger y SignalR en `/hubs/production`.
- `Procemmex.Worker`: suscripciones Kepware, reconexión exponencial y publicación a la API interna.

La primera lectura de un contador OPC establece la línea base. Sólo incrementos positivos de hasta 1,000 piezas generan producción; un reinicio o desbordamiento del contador no crea piezas falsas. Las lecturas con calidad OPC distinta de `Good` se guardan para diagnóstico pero no afectan producción.

## Requisitos

- .NET 8 SDK
- SQL Server 2019 o posterior (Express es suficiente para una instalación inicial)
- Kepware con OPC UA habilitado

## Instalación

1. Copiar `src/Procemmex.Api/appsettings.json` y `src/Procemmex.Worker/appsettings.json` a archivos de ambiente o usar variables/Secret Manager. Cambiar la cadena `IndustrialDatabase` y usar el mismo secreto largo en `InternalApi:Key` y `Api:InternalKey`.
2. Crear/actualizar la base con EF:

   ```powershell
   dotnet ef database update --project src/Procemmex.Infrastructure --startup-project src/Procemmex.Api
   ```

   Como alternativa, ejecutar `database/initial.sql`; es idempotente y contiene el historial de migración.
3. Iniciar primero la API y después el Worker:

   ```powershell
   dotnet run --project src/Procemmex.Api
   dotnet run --project src/Procemmex.Worker
   ```

4. Abrir `/swagger` en ambiente Development. `/health` permite comprobar que la API está activa.

El seed crea las áreas y máquinas Láser, Dobladora y Punzonadora; los turnos 07:00–17:00 y 22:00–07:00; un tipo de scrap y un motivo de paro iniciales. El segundo turno cruza medianoche y se resuelve automáticamente usando la zona horaria local del servidor.

## Configuración Kepware

Agregar un registro en `OpcServers` y configurar sus `OpcTags` mediante `/api/opc-tags`. El `NodeId` debe coincidir con Kepware, por ejemplo `ns=2;s=Channel1.Device1.GoodCounter`. Los propósitos principales son `GoodCounter`, `MachineRunning`, `Alarm` y `CycleTime`. `SamplingIntervalMs`, `CommunicationTimeoutSeconds` y los registros de máquinas/tags permiten crecer sin cambios de código.

Para producción se recomienda certificado OPC UA y `UseSecurity=true`. Las contraseñas y claves no deben mantenerse en `appsettings.json`: usar variables de entorno, Secret Manager o un almacén de secretos. El campo `ProtectedPassword` está previsto para texto protegido por la instalación.

### Modos de seguridad OPC UA

La instalación inicial usa `OpcUa:UseSecurity=false`, `SecurityMode=None`, `SecurityPolicy=None` y acceso anónimo. En este modo el Worker selecciona exclusivamente el endpoint Kepware `None/None`; no busca, genera ni valida certificados. Si Kepware no lo publica, se registra un error descriptivo y no se intenta un endpoint seguro distinto.

Para habilitar seguridad, configurar `UseSecurity=true`, `SecurityMode=Sign` o `SignAndEncrypt` y una política como `Basic256Sha256`. El certificado de aplicación con clave privada debe existir previamente en `ApplicationCertificateStorePath`. Los certificados del servidor se validan contra `TrustedPeerStorePath`/`TrustedIssuerStorePath` y los rechazados permanecen en `RejectedCertificateStorePath`. No existe degradación automática a `None/None`, y `AutoAcceptUntrustedCertificates=true` se rechaza al arrancar en ambiente `Production`.

## Integración ERP

`POST /api/erp/orders/import` recibe `multipart/form-data`:

- `connectorType=csv` o `xlsx` y `file`: columnas `ErpOrderNumber`, `PartNumber`, `PartDescription`, `RequiredQuantity`, `DueDate`. Hay un ejemplo en `samples/orders.csv`.
- `connectorType=api` y `settingId`: `ConfigurationJson` contiene `{ "url": "https://...", "apiKey": "..." }` y la respuesta es una lista con esos mismos campos.
- `connectorType=sql` y `settingId`: `ConfigurationJson` contiene `{ "connectionString": "...", "query": "SELECT ..." }`. La consulta debe devolver los cinco alias anteriores.

Cada número ERP se importa de forma idempotente: se inserta si no existe y se actualiza si ya existe. Para Global Shop se debe elegir el conector permitido por la instalación real; no se asume que su esquema SQL sea estable.

## Flujo operativo

1. Importar o crear la orden.
2. `POST /api/production-orders/{id}/assign` con `machineId` y `operatorId` opcional.
3. Iniciar, pausar o cerrar con los endpoints correspondientes.
4. Las piezas buenas llegan por contador OPC o API; scrap y reproceso se registran en sus endpoints.
5. Una orden se marca `Completed` sólo cuando `FinalGoodQuantity >= RequiredQuantity` y se cumplieron los pasos obligatorios de la ruta (o existe liberación autorizada). Scrap y reproceso nunca cubren la cantidad requerida. `TotalProducedQuantity` es una columna calculada SQL: piezas finales buenas + scrap; el reproceso no crea piezas físicas adicionales.

Eventos SignalR: `MachineUpdated`, `OrderUpdated`, `PieceProduced`, `ScrapRegistered`, `ReworkRegistered`, `DowntimeStarted`, `DowntimeEnded`, `AlertCreated`, `OperationUpdated`, `QuantityTransferred`, `StationSkipped`, `TraceabilityUpdated`, `ReworkStarted`, `ReworkCompleted`, `PieceHeld` y `PieceReleased`.

## Estaciones, rutas flexibles y trazabilidad

La jerarquía es `Area -> Station -> Machine`. Los registros iniciales incluyen una estación por área, pero pueden agregarse nuevas estaciones y máquinas mediante API sin cambios de código.

Las rutas se versionan por número de parte y se forman con `PartRouteStep` y `RouteStepTransition`; no existe una secuencia fija Láser/Dobladora/Punzonadora. Una transición automática transfiere la salida disponible en cuanto alcanza `TransferBatchSize`. Esto permite que varias operaciones trabajen simultáneamente sobre lotes parciales de la misma orden.

Endpoints principales nuevos:

- `GET/POST /api/stations`
- `GET/POST /api/routes` y `GET /api/routes/by-part/{partNumber}`
- `GET /api/production-orders/{id}/operations`
- `POST /api/production-orders/{id}/operations/{operationId}/assign`
- `POST /api/operations/{id}/produce|transfer|skip|rework`
- `GET /api/production-orders/{id}/traceability`
- `GET /api/lots/{id}/traceability`
- `GET /api/pieces/{id}/traceability`

El modo de trazabilidad de la orden puede ser `Quantity`, `Lot` o `IndividualPiece`. En modo lote cada movimiento requiere `lotId`; en modo pieza requiere `pieceUnitId` y cantidad 1. `TraceabilityEvent` es append-only: EF rechaza modificaciones o eliminaciones.

Entre 17:00 y 22:00 no hay turno ordinario; los eventos se clasifican como `OutsideShift`. Un turno extraordinario configurable puede cubrir ese intervalo.

Ejemplos listos para Swagger o Postman: `samples/create-route.json`, `samples/transfer.json`, `samples/skip.json` y `samples/rework.json`.

## Reportes

`GET /api/reports?from=...&to=...` acepta además `shiftId`, `areaId`, `machineId`, `orderId` y `operatorId`. Devuelve producción buena/scrap/reproceso, tasa de scrap, minutos de paro, disponibilidad usada como eficiencia de máquina, desglose por turno y eventos auditables. `/api/dashboard` resume máquinas, órdenes activas y cantidades.

## Operación segura

- Mantener SQL Server en red local y firewall; no publicar el puerto 1433.
- Publicar únicamente la API detrás de HTTPS y agregar autenticación/autorización corporativa antes de acceso externo.
- Restringir CORS a los orígenes del frontend.
- Rotar el secreto de la API interna y ejecutar API/Worker con cuentas de servicio de mínimo privilegio.
- Definir retención/particionado para `TagReadings` y respaldos de SQL antes de producción.

## Pruebas

```powershell
dotnet test tests/Procemmex.Tests/Procemmex.Tests.csproj
```

La suite contiene pruebas unitarias de cantidades/reproceso/OPC, flujos de ruta y pruebas de integración de los endpoints existentes y nuevos.
