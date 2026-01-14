# Distributed Todo System

This project allows users to create, manage, and track tasks using a distributed system architecture. It utilizes microservices, event-driven communication, and a micro-frontend user interface to ensure scalability and separation of concerns.

## Technology Stack

*   **Backend Framework**: .NET 8 (C#)
*   **Frontend Framework**: React 18, Vite, TypeScript
*   **Database**: MySQL 8.0
*   **Message Broker**: RabbitMQ
*   **Event Streaming**: Kafka, Zookeeper
*   **Caching & SignalR Backplane**: Redis 7
*   **Containerization**: Docker, Docker Compose
*   **Load Balancer**: Nginx

## Architecture

### C4 Context Diagram

![C4 Context Diagram](diagrams/c4_context_diagram.png)

### C4 Container Diagram

![C4 Container Diagram](diagrams/c_4_container_diagram.png)

### UML Component Diagram

![UML Component Diagram](diagrams/uml_component_diagram.png)

## Services

*   **API Gateway**: This service acts as the central entry point for all external requests. It implements reverse proxy routing and enforces security using JWT (JSON Web Tokens). Unauthenticated requests are rejected at this layer, protecting the internal microservices from unauthorized access.


*   **Task Service**: The core domain service responsible for managing task persistence in MySQL. Designed for high throughput, it offloads heavy processing by publishing `task.created` events to a RabbitMQ exchange immediately after a task is recorded, ensuring a responsive user experience.


*   **Worker Service**: A dedicated background processor that handles long-running operations. It subscribes to the RabbitMQ queue, processing tasks asynchronously with a simulated delay to represent CPU-intensive work. Once processing is complete, it calls the Task Service to update the status to "Done".


*   **Notification Service**: Facilitates real-time communication between the backend and the user interface. It listens for `task.status.changed` events from the message broker and pushes immediate updates to connected clients via SignalR. A Redis backplane is utilized to support horizontal scaling of the notification instances.


*   **Analytics Service**: A data aggregation service that monitors system usage. It connects to a Kafka topic to consume a stream of task-related events. Statistics are calculated and stored in an in-memory snapshot, allowing for fast retrieval of real-time metrics without querying the operational database.


*   **FaaS Export Service**: Implemented as a stateless, function-as-a-service component. Its sole responsibility is to fetch task data and transform it into JSON or CSV formats for user download. This isolation ensures that export operations do not impact the performance of the main application.


*   **Frontend (Host & Remote)**: Built using a Micro-Frontend architecture powered by Webpack Module Federation. The **Host App** serves as the application shell, handling authentication and global navigation, while the **Remote App** (Todo Module) is dynamically loaded to provide the task management user interface, demonstrating independent deployment capabilities.

## Project Structure

```
todo-system/
├── AnalyticsService/       # Consumes Kafka events for stats
├── FaaSExportService/      # Exports data to JSON/CSV
├── Gateway/                # API Gateway
├── NotificationService/    # Real-time updates via SignalR & Redis
├── TaskService/            # Core logic, MySQL DB, RabbitMQ producer
├── WorkerService/          # Background worker
├── frontend/               # Frontend applications
│   ├── host/               # Micro-frontend Host (Shell)
│   └── todo-remote/        # Micro-frontend Remote (Todo App)
├── nginx/                  # Nginx Load Balancer config
└── docker-compose.yml      # Container configuration
```

## How to Run

1.  Navigate to the project root directory.
2.  Start the containers:
    ```bash
    docker-compose up -d --build
    ```
3.  Access the application at `http://localhost:8080`.
4.  Login credentials: `admin` / `admin`.
