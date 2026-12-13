# TP - Comunicación por paso de mensajes en SD

Sistemas Distribuidos - ISI - UTN FRCU

Estructura:

```
Ejercicio1-REST/       InventoryService + OrdersService (REST)
Ejercicio2-RabbitMQ/   OrdersService + NotificationService + RabbitMQ
Ejercicio3-Kafka/      OrdersService + NotificationService + AnalyticsService + Kafka
```

Cada carpeta tiene su `docker-compose.yml`. Para correr cualquiera:

```bash
cd EjercicioX-...
docker-compose up --build
```

Las preguntas teóricas del TP están desarrolladas en un PDF aparte.

## Ejercicio 1 – Comunicación síncrona con REST

`OrdersService` recibe el pedido y antes de confirmarlo le consulta a `InventoryService` por HTTP si hay stock. Si hay, le pide que descuente el stock y confirma el pedido. Si no hay, devuelve 400. Si `InventoryService` no responde devuelve 503.

Endpoints:

- InventoryService (puerto 5001)
  - `GET /api/inventory` lista el stock
  - `GET /api/inventory/check/{productId}/{cantidad}`
  - `POST /api/inventory/descontar`
- OrdersService (puerto 5000)
  - `GET /api/orders`
  - `POST /api/orders`

Prueba:

```bash
curl -X POST http://localhost:5000/api/orders -H "Content-Type: application/json" -d "{\"productId\":\"P001\",\"cantidad\":3}"
# -> 200, pedido CONFIRMADO

curl -X POST http://localhost:5000/api/orders -H "Content-Type: application/json" -d "{\"productId\":\"P003\",\"cantidad\":1}"
# -> 400, no hay stock

docker stop inventory
curl -X POST http://localhost:5000/api/orders -H "Content-Type: application/json" -d "{\"productId\":\"P001\",\"cantidad\":1}"
# -> 503, InventoryService no disponible
```

Con la última prueba se ve el problema de la comunicación síncrona: si se cae inventario, no se pueden crear pedidos.

### gRPC vs REST en este escenario

| | REST | gRPC |
|---|---|---|
| Protocolo | HTTP/1.1 (normalmente) | HTTP/2 |
| Formato | JSON (texto) | Protocol Buffers (binario) |
| Contrato | No obligatorio (se puede documentar con Swagger) | Obligatorio, archivo `.proto` |
| Rendimiento | Más lento, mensajes más grandes | Más rápido, mensajes más chicos |
| Facilidad de prueba | Se prueba con navegador, curl, Postman | Necesita herramientas especiales (grpcurl) |
| Streaming | No nativo | Soporta streaming en los dos sentidos |
| Uso desde navegador | Directo | Necesita gRPC-Web |

Para este caso (un servicio interno que le pregunta a otro si hay stock) gRPC sería una buena opción porque es comunicación entre microservicios internos, la consulta es chica y se hace muchas veces, y con gRPC tendríamos menos latencia y un contrato tipado generado desde el `.proto` (no hay errores por nombres de campos mal escritos). REST es más simple de implementar y probar, y conviene más si el servicio también lo tiene que consumir un frontend o un tercero.

De todas formas, en los dos casos la comunicación sigue siendo síncrona, así que el problema de que OrdersService dependa de que InventoryService esté vivo es el mismo con REST o con gRPC.

---

## Ejercicio 2 – Comunicación asíncrona con RabbitMQ

`OrdersService` recibe el pedido por `POST /api/orders`, lo guarda y publica un mensaje "Pedido Creado" en la cola `pedidos_creados`. Responde enseguida con 202 (Accepted) sin esperar a nadie. `NotificationService` está escuchando la cola y por cada mensaje "envía" el correo al cliente (está simulado con un `Console.WriteLine`).

Configuración usada:

- Cola durable (`durable: true`) y mensajes persistentes (`Persistent = true`), así si se reinicia RabbitMQ no se pierden.
- Ack manual en el consumidor: el mensaje se confirma recién después de enviar el correo.
- `prefetchCount = 1` para que procese de a un mensaje.

Prueba:

```bash
curl -X POST http://localhost:5000/api/orders -H "Content-Type: application/json" -d "{\"cliente\":\"Juan\",\"email\":\"juan@mail.com\",\"productId\":\"P001\",\"cantidad\":2}"
```

En los logs de `notification` aparece el correo enviado. El panel de RabbitMQ está en http://localhost:15672 (guest/guest).

### ¿Qué ocurre si NotificationService está caído temporalmente?

Los pedidos se siguen creando sin problema, porque OrdersService no depende de NotificationService, solo deja el mensaje en la cola. Los mensajes se van acumulando en `pedidos_creados` (se puede ver en el panel de RabbitMQ). Cuando NotificationService vuelve a levantar, se conecta a la cola y procesa todos los mensajes pendientes, así que los correos se envían igual, pero con demora.

Para probarlo:

```bash
docker stop notification
# crear 2 o 3 pedidos con el curl de arriba -> en el panel se ven los mensajes en la cola
docker start notification
# notification procesa los mensajes acumulados
```

Esto funciona porque la cola es durable, los mensajes son persistentes y el ack es manual. Si el servicio se cae en medio del envío de un correo (antes del ack), RabbitMQ vuelve a entregar ese mensaje, por eso podría llegar un correo duplicado. Si en vez de eso usáramos `autoAck: true` (como en la guía), el mensaje se borra apenas se entrega y si el servicio se cae procesándolo se pierde. Y si la cola no fuera durable y además se reiniciara RabbitMQ, se perderían los mensajes pendientes.

---

## Ejercicio 3 – Procesamiento de eventos con Kafka

`OrdersService` publica un evento en el topic `pedidos-estados` cada vez que cambia el estado de un pedido:

- `POST /api/orders` → CREADO
- `PUT /api/orders/{id}/confirmar` → CONFIRMADO
- `PUT /api/orders/{id}/enviar` → ENVIADO

Como key del mensaje se usa el id del pedido, así todos los eventos de un mismo pedido caen en la misma partición y se leen en orden.

Hay dos consumidores del mismo topic, cada uno con su propio `GroupId`:

- `NotificationService` (group `notification-service`): manda un correo según el estado.
- `AnalyticsService` (group `analytics-service`): cuenta pedidos por estado y unidades vendidas por producto.

Como están en grupos distintos, los dos reciben todos los eventos.

Los dos consumidores tienen `EnableAutoCommit = false` y hacen `Commit()` recién después de procesar cada evento. Si un servicio se cae, al volver a levantar sigue desde el último offset que confirmó: no se saltea eventos (como pasaría con el auto-commit, que confirma el offset sin importar si el evento se procesó o no).

Prueba:

```bash
curl -X POST http://localhost:5000/api/orders -H "Content-Type: application/json" -d "{\"cliente\":\"Ana\",\"email\":\"ana@mail.com\",\"productId\":\"P002\",\"cantidad\":5}"
# copiar el id que devuelve
curl -X PUT http://localhost:5000/api/orders/{id}/confirmar
curl -X PUT http://localhost:5000/api/orders/{id}/enviar

docker logs notification
docker logs analytics
```

### ¿Qué diferencias notarías entre usar Kafka y RabbitMQ en este escenario?

- **Varios consumidores del mismo evento:** en Kafka es directo, cada servicio usa su propio consumer group y lee todos los eventos. En RabbitMQ habría que usar un exchange fanout o topic con una cola para cada servicio, porque si los dos leen de la misma cola cada mensaje le llega solo a uno.
- **Persistencia e historial:** en Kafka los eventos quedan guardados aunque ya se hayan leído (hasta que vence la retención). Si mañana agregamos otro servicio (por ejemplo facturación) puede leer todos los eventos desde el principio. También AnalyticsService puede reprocesar todo si cambia la forma de calcular. En RabbitMQ el mensaje se borra cuando se confirma, no hay forma de volver a leerlo.
- **Orden:** en Kafka el orden está garantizado dentro de una partición, y usando el id del pedido como key los estados CREADO → CONFIRMADO → ENVIADO de un pedido llegan en orden. En RabbitMQ con una sola cola y un consumidor también hay orden, pero si se agregan más consumidores se puede perder.
- **Quién lleva el control:** en RabbitMQ el broker sabe qué se entregó y qué no (acks). En Kafka cada consumidor guarda su offset y decide desde dónde leer.
- **Caída de un consumidor:** en los dos casos los mensajes no se pierden. En Kafka cuando el consumidor vuelve sigue desde su último offset commiteado.
- **Complejidad y volumen:** RabbitMQ es más liviano y simple para tareas puntuales (como mandar un mail por pedido). Kafka está pensado para mucho volumen de eventos y para tener el historial, pero es más pesado de levantar y configurar.

Para este caso, donde varios servicios distintos tienen que reaccionar a los mismos cambios de estado y puede interesar guardar el historial de eventos para análisis, Kafka se adapta mejor. Para el ejercicio 2, donde solo había que mandar un correo por pedido, RabbitMQ alcanza y es más simple.
