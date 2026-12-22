# SPEC Layer Guide: .NET Integrations, Messaging & Jobs

Load this guide when `*.csproj` references MassTransit, Azure Service Bus, NServiceBus, RabbitMQ, Hangfire, Quartz, Refit, SignalR, or `Microsoft.FeatureManagement`, or when `IHostedService`, `BackgroundService`, or `appsettings*.json` files are present.

## What to Extract (always cite `file:line`)

### 1. Message Consumers & Producers
- **MassTransit / NServiceBus / Azure Service Bus / RabbitMQ:**
  - Classes implementing `IConsumer<TMessage>`, `IHandleMessages<TMessage>`, or `ServiceBusProcessor`.
  - Topic/queue names (from attributes, registration code, or `appsettings*.json`).
  - Message contract types (`TMessage`) and their fields.
  - Side effects: which tables/columns the consumer reads or writes (feed into the Read/Write Matrix as `message-consumer`).
  - Producers: `IPublishEndpoint.Publish`, `ISendEndpoint.Send`, `ServiceBusSender.SendMessageAsync`.

### 2. Background & Scheduled Jobs
- **Hangfire / Quartz / `IHostedService` / `BackgroundService`:**
  - Job class and entry method, cron schedule or interval (e.g., `RecurringJob.AddOrUpdate`, comments/attributes), retry attributes (`[AutomaticRetry(Attempts = ...)]`).
  - Business rules embedded in jobs (e.g., duplicated stalled-application cutoffs!) and DB tables/columns read or written (`background-job`).

### 3. External HTTP Clients, Webhooks & Real-Time
- Typed `HttpClient` registrations (`AddHttpClient<T>`), Refit interfaces (`[Get]`, `[Post]`), webhook handlers, and SignalR `Hub` classes.
- Record target service names, base URLs (non-secret), and retry/circuit-breaker policies (Polly).

### 4. Configuration & Feature Flags (`appsettings*.json`)
- Extract non-secret operational settings: topic/queue names, feature flags (`FeatureManagement`), thresholds, and external service names.
- **Mandatory Secret Redaction:** NEVER copy passwords, `Password=...`, `SharedAccessKey=...`, API keys, bearer tokens, or client secrets into specs or JSON sidecars. Replace the secret portion with `<REDACTED>`.
