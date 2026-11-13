# Happy Headlines System

## Architecture

### C4 Diagrams
> Note: In the project description, it's specified that users can also share articles, however no part of the system indicates that anything related to that should be implemented. Therefore, I have left this out of the diagrams.

#### Container Diagram
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/container-diagram-dark.png">
  <img alt="C4 container diagram for Happy Headlines system" src="./docs/figures/container-diagram-light.png">
</picture>

### Article Management
Management and storage of published articles.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-management-container-diagram-dark.png">
  <img alt="Container view" src="./docs/figures/article-management-container-diagram-light.png" width="300">
</picture>

##### Component Diagram
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-service-component-diagram-dark.png">
  <img alt="Component diagram" src="./docs/figures/article-service-component-diagram-light.png" >
</picture>

##### Scaling
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-architecture-diagram-dark.png">
  <img alt="ArticleService and ArticleDatabase architecture diagram" src="./docs/figures/article-architecture-diagram-light.png">
</picture>
<br><br>

The `ArticleService` is horizontally scaled across three instances using Docker Swarm. Incoming requests are distributed between the available instances.  

The `ArticleDatabase` is split by continent, with one database for each continent and an additional global database for articles relevant worldwide.  

Each `ArticleService` instance can access all eight databases and routes database operations according to the continent specified by the request.

#### ArticleService
Manages published articles and subscribes to publication events.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Articles/{continent}` | Create a published article in the specified continent database | `CreateArticleRequest` | 201, 400 |
| `GET` | `/Articles/{continent}/{id}` | Retrieve a published article | — | 200, 400, 404 |
| `GET` | `/Articles/{continent}` | Retrieve an article by publication date | — | 200, 400, 404 |
| `PATCH` | `/Articles/{continent}/{id}` | Update a published article | `UpdateArticleRequest` | 204, 400, 404 |
| `DELETE` | `/Articles/{continent}/{id}` | Delete a published article | — | 204, 400, 404 |

##### Path Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `continent` | `Continent` | Yes | Continent identifying the article database |
| `id` | GUID | Yes | Public article identifier |

Valid `continent` values:
- `Africa`
- `Antarctica`
- `Asia`
- `Europe`
- `NorthAmerica`
- `Oceania`
- `SouthAmerica`
- `Global`

##### Query Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `publicationDate` | DateOnly | Yes | Publication date in `YYYY-MM-DD` format |

The `publicationDate` parameter is used by `GET /Articles/{continent}`.

##### Request Bodies

###### CreateArticleRequest
Used by `POST /Articles/{continent}`.

| Property | Type | Required | Description |
|---|---|---|---|
| `author` | string | Yes | Article author (max. 100 characters) |
| `title` | string | Yes | Article title (max. 200 characters) |
| `content` | string | Yes | Article content |

Example:
```json
{
  "author": "Jane Doe",
  "title": "Example Article",
  "content": "Example article content."
}
```

###### UpdateArticleRequest
Used by `PATCH /Articles/{continent}/{id}`.

| Property | Type | Required | Description |
|---|---|---|---|
| `author` | string | No | Updated article author (max. 100 characters) |
| `title` | string | No | Updated article title (max. 200 characters) |
| `content` | string | No | Updated article content |

Example:
```json
{
  "title": "Updated Article Title"
}
```

Provided fields cannot be empty or contain only whitespace. Omitted or `null` fields are not updated.

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Article retrieved successfully |
| 201 Created | Article created successfully |
| 204 No Content | Article updated or deleted successfully |
| 400 Bad Request | Request validation or parameter binding failed |
| 404 Not Found | Requested article does not exist |

##### Response Bodies

###### ArticleResponse
Returned by:
- `POST /Articles/{continent}`
- `GET /Articles/{continent}/{id}`
- `GET /Articles/{continent}`

| Property | Type | Nullable | Description |
|---|---|---|---|
| `id` | GUID | No | Public article identifier |
| `author` | string | No | Article author |
| `title` | string | No | Article title |
| `content` | string | No | Article content |
| `publicationTimestampUtc` | DateTime | No | Article publication timestamp in UTC |
| `lastUpdatedTimestampUtc` | DateTime | Yes | Timestamp of the last article update in UTC |

##### Internal Flows
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-service-flow-dark.png">
  <img alt="Article flow controller" src="./docs/figures/article-service-flow-light.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-service-flow-rabbitmq-dark.png">
  <img alt="Article flow message queue" src="./docs/figures/article-service-flow-rabbitmq-light.png">
</picture>

### ArticleDatabase
Stores published articles. Contains `articles` table.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-database-dark.png">
  <img alt="Articles table" src="./docs/figures/article-database-light.png" width="300" >
</picture>

### Comment Management
Management, storage, and profanity filtering of comments.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-management-container-diagram-dark.png">
  <img alt="Container view" src="./docs/figures/comment-management-container-diagram-light.png" width="550">
</picture>

##### Fault Isolation between Services
Within this scope, fault isolation is supported by:
- Each service owns its own database.
- A circuit breaker limits the impact of ProfanityService failures on CommentService.
- Operations that don't require profanity filtering can continue independently.

However, the implementation does not fully satisfy strict swimlane principles, as successful comment creation and content updates depend on a response from ProfanityService.

#### ProfanityService
Filters profanity from content.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Profanities/filter` | Filter profanity from content | `FilterContentRequest` | 200, 400 |

##### Request Bodies

###### FilterContentRequest
Used by `POST /Profanities/filter`.

| Property | Type | Required | Description |
|---|---|---|---|
| `content` | string | Yes | Content to filter for profanity |

Example:
```json
{
  "content": "Example content to filter."
}
```

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Content filtered successfully |
| 400 Bad Request | Request validation failed |

##### Response Bodies

###### FilterContentResponse
Returned by `POST /Profanities/filter`.

| Property | Type | Nullable | Description |
|---|---|---|---|
| `content` | string | No | Content with profanity filtered |

Example:
```json
{
  "content": "Filtered content."
}
```

##### Internal Flow
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/profanity-service-flow-dark.png">
  <img alt="Profanity flow" src="./docs/figures/profanity-service-flow-light.png">
</picture>

#### ProfanityDatabase
Contains `profanities` table.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/profanity-database-dark.png">
  <img alt="Profanities table" src="./docs/figures/profanity-database-light.png" width="220" >
</picture>

> Note: `term` also has a unique index on `lower(term)`, enforcing case-insensitive uniqueness.

#### CommentService
Manages comments.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Comments/{articleId}` | Create a comment for an article | `CreateCommentRequest` | 201, 400 |
| `GET` | `/Comments/article/{articleId}` | Retrieve all comments for an article | — | 200, 400 |
| `GET` | `/Comments/{id}` | Retrieve a comment by ID | — | 200, 400, 404 |
| `PATCH` | `/Comments/{id}` | Update a comment | `UpdateCommentRequest` | 204, 400, 404 |
| `DELETE` | `/Comments/{id}` | Delete a comment | — | 204, 400, 404 |

##### Path Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `articleId` | GUID | Yes | Public identifier of the article |
| `id` | GUID | Yes | Public identifier of the comment |

All path parameters are required.

##### Request Bodies

###### CreateCommentRequest
Used by `POST /Comments/{articleId}`.

| Property | Type | Required | Description |
|---|---|---|---|
| `author` | string | Yes | Comment author (max. 100 characters) |
| `content` | string | Yes | Comment content (max. 2000 characters) |

Example:
```json
{
  "author": "Jane Doe",
  "content": "Example comment content."
}
```

###### UpdateCommentRequest
Used by `PATCH /Comments/{id}`.

| Property | Type | Required | Description |
|---|---|---|---|
| `content` | string | No | Updated comment content (max. 2000 characters) |

Example:
```json
{
  "content": "Updated comment content."
}
```

The `content` field cannot be empty or contain only whitespace when provided with a non-null value.

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Comment or comments retrieved successfully |
| 201 Created | Comment created successfully |
| 204 No Content | Comment updated or deleted successfully |
| 400 Bad Request | Request validation or parameter binding failed |
| 404 Not Found | Requested comment does not exist |

##### Response Bodies

###### CommentResponse
Returned by:
- `POST /Comments/{articleId}`
- `GET /Comments/article/{articleId}`
- `GET /Comments/{id}`

| Property | Type | Nullable | Description |
|---|---|---|---|
| `id` | GUID | No | Public comment identifier |
| `articleId` | GUID | No | Public identifier of the associated article |
| `author` | string | No | Comment author |
| `content` | string | No | Comment content |
| `creationTimestampUtc` | DateTime | No | Comment creation timestamp in UTC |
| `lastUpdatedTimestampUtc` | DateTime | Yes | Timestamp of the last comment update in UTC |

`GET /Comments/article/{articleId}` returns a collection of `CommentResponse` objects.

##### Internal Flow
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-service-flow-dark.png">
  <img alt="Comment flow" src="./docs/figures/comment-service-flow-light.png">
</picture>

##### Circuit Breaker Pattern
- Implemented with Polly to handle failures when communicating with ProfanityService.
- Monitors requests over a 10-second period and opens when at least 3 requests have been made and 50% or more have failed
- Prevents further requests to ProfanityService for 30 seconds while the circuit is open.
- Allows a test request after 30 seconds to determine whether ProfanityService has recovered.
- If ProfanityService remains unavailable, comment creation and content updates fail, while comment retrieval and deletion remain available.

##### CommentDatabase
Stores profanity-filtered comments. Contains `comments` table.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-database-dark.png">
  <img alt="Comments table" src="./docs/figures/comment-database-light.png" width="300" >
</picture>

### Monitoring
Shared library that provides reusable logging and tracing functionality across services using Serilog and OpenTelemetry.  
Service names identify the source of traces.  

### Draft Management
Management and storage of drafts.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/draft-management-container-digram-dark.png">
  <img alt="Container view" src="./docs/figures/draft-management-container-diagram-light.png" width="500">
</picture>

##### Monitoring Plan
Focus on logging significant events and tracing application operations to support troubleshooting without generating unnecessary logs. Collection of logs and traces centrally to simplify troubleshooting.

<b>Logging:</b>
- Use information logs for successful operations that modify data to provide a record of changes.
- Use warning logs for unsuccessful update and delete operations to highlight potentially unexpected or problematic behaviour.
- Use debug logs for less significant events, such as retrieval of nonexisting drafts.
- Avoid logging method invocation as tracing will provide visibility into operation execution.

<b>Tracing:</b>
- Trace all CRUD operations to identify execution times and potential performance issues.
- Trace incoming HTTP requests and support tracing outgoing HTTP calls to provide visibility across service boundaries.

#### DraftService
Manages drafts.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Drafts` | Create a new draft | `DraftRequest` | 201, 400 |
| `GET` | `/Drafts/{id}` | Retrieve a draft by ID | — | 200, 400, 404 |
| `PUT` | `/Drafts/{id}` | Update a draft | `DraftRequest` | 204, 400, 404 |
| `DELETE` | `/Drafts/{id}` | Delete a draft | — | 204, 400, 404 |

##### Path Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | GUID | Yes | Public identifier of the draft |

##### Request Bodies

###### DraftRequest
Used by:
- `POST /Drafts`
- `PUT /Drafts/{id}`

| Property | Type | Required | Description |
|---|---|---|---|
| `author` | string | No | Draft author (max. 100 characters) |
| `title` | string | No | Draft title (max. 200 characters) |
| `content` | string | No | Draft content |

All properties are optional and nullable.

Example:
```json
{
  "author": "Jane Doe",
  "title": "Example Draft",
  "content": "Example draft content."
}
```

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Draft retrieved successfully |
| 201 Created | Draft created successfully |
| 204 No Content | Draft updated or deleted successfully |
| 400 Bad Request | Request validation or parameter binding failed |
| 404 Not Found | Requested draft does not exist |

##### Response Bodies

###### DraftResponse
Returned by:
- `POST /Drafts`
- `GET /Drafts/{id}`

| Property | Type | Nullable | Description |
|---|---|---|---|
| `id` | GUID | No | Public draft identifier |
| `author` | string | Yes | Draft author |
| `title` | string | Yes | Draft title |
| `content` | string | Yes | Draft content |
| `creationTimestampUtc` | DateTime | No | Draft creation timestamp in UTC |
| `lastUpdatedTimestampUtc` | DateTime | Yes | Timestamp of the last draft update in UTC |

##### Internal Flow
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/draft-service-flow-dark.png">
  <img alt="Draft flow" src="./docs/figures/draft-service-flow-light.png">
</picture>

##### Monitoring Implementation
<b>Logging:</b>
- Structured logging using Serilog with logs collected centrally in Seq.
- Information logs for successful creation, update, and deletion of drafts.
- Warning logs for unsuccessful attempts to update or delete drafts that do not exist.
- Debug logs when attempting to retrieve a draft that does not exist.

<picture>
  <img alt="DraftService logs" src="./docs/figures/draft-logs.png">
</picture>

<b>Tracing:</b>
- Tracing using OpenTelemetry, with traces collected centrally in Aspire Dashboard.
- Traces the execution of DraftService's CRUD operations, including their duration.
- Automatic instrumentation captures incoming HTTP requests and supports tracing of outgoing HTTP calls.

<picture>
  <img alt="DraftService traces" src="./docs/figures/draft-traces.png">
</picture>

##### DraftDatabase
Stores drafts. Contains `drafts` table.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/draft-database-dark.png">
  <img alt="Drafts table" src="./docs/figures/draft-database-light.png" width="300" >
</picture>

### Messaging
Shared library. Uses RabbitMQ to provide reusable functionality for asynchronous communication between services, including event publishing, consumption, and distributed tracing.

### Publication
Publication, distribution, storage, and newsletter retrieval of published articles.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/publication-container-diagram-dark.png">
  <img alt="Container view" src="./docs/figures/publication-container-diagram-light.png">
</picture>

##### Distributed Tracing Plan
- Trace significant application operations related to publication and newsletter retrieval to identify execution times and potential performance issues in this scope.
- Trace incoming HTTP requests and outgoing HTTP calls to provide visibility across service boundaries.
- Trace RabbitMQ message publishing and consumption to track asynchronous communication between services.
- Propagate trace context across HTTP and RabbitMQ communication to maintain connected distributed traces.

##### Distributed Tracing Implementation
- Tracing using OpenTelemetry with traces collected centrally in Aspire Dashboard.
- Traces significant application operations related to publication and newsletter retrieval in PublisherService, ArticleService, and NewsletterService, including their duration.
- Automatic instrumentation captures incoming HTTP requests and outgoing HTTP calls.
- Traces RabbitMQ message publishing and consumption using producer and consumer spans.
- Trace context propagation through RabbitMQ message headers maintains connected traces across asynchronous service boundaries.

<picture>
  <img alt="Publication trace" src="./docs/figures/publication-trace.png">
</picture>

<br>

<picture>
  <img alt="Daily newsletter trace" src="./docs/figures/daily-newsletter-trace.png">
</picture>

<br>

<picture>
  <img alt="Traces dashboard" src="./docs/figures/traces-dashboard.png">
</picture>

#### PublisherService
Publishes articles to queue.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Publications` | Publish an article through the messaging system | `CreatePublicationRequest` | 202, 400 |

##### Request Bodies

###### CreatePublicationRequest
Used by `POST /Publications`.

| Property | Type | Required | Description |
|---|---|---|---|
| `author` | string | Yes | Article author |
| `title` | string | Yes | Article title |
| `content` | string | Yes | Article content |
| `continent` | `Continent` | Yes | Continent in which the article should be published |

Valid `continent` values:
- `Africa`
- `Antarctica`
- `Asia`
- `Europe`
- `NorthAmerica`
- `Oceania`
- `SouthAmerica`
- `Global`

Example:
```json
{
  "author": "Jane Doe",
  "title": "Example Article",
  "content": "Example article content.",
  "continent": "Europe"
}
```

##### HTTP Responses
| Status | Description |
|---|---|
| 202 Accepted | Publication request accepted for processing |
| 400 Bad Request | Request validation failed |

The `202 Accepted` response indicates that the publication request was accepted, but does not guarantee that the article has been persisted by ArticleService.

##### Internal Flow
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/publisher-service-flow-dark.png">
  <img alt="Publisher flow" src="./docs/figures/publisher-service-flow-light.png">
</picture>

#### NewsletterService
Subscribes to published article events and retrieves articles for daily newsletters.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `GET` | `/Newsletters/{continent}/daily` | Retrieve the daily newsletter for a continent and date | — | 200, 204, 400 |

##### Path Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `continent` | `Continent` | Yes | Continent for which to retrieve the newsletter |

Valid `continent` values:
- `Africa`
- `Antarctica`
- `Asia`
- `Europe`
- `NorthAmerica`
- `Oceania`
- `SouthAmerica`
- `Global`

##### Query Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `date` | DateOnly | Yes | Newsletter date in `YYYY-MM-DD` format |

Example:
```http
GET /Newsletters/Europe/daily?date=2026-11-04
```

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Daily newsletter retrieved successfully |
| 204 No Content | No newsletter exists for the specified continent and date |
| 400 Bad Request | Parameter binding failed |

##### Response Bodies

###### NewsletterResponse
Returned by `GET /Newsletters/{continent}/daily` when a newsletter exists.

| Property | Type | Nullable | Description |
|---|---|---|---|
| `date` | DateOnly | No | Newsletter date |
| `article` | `ArticleResponse` | No | Article included in the newsletter |

###### ArticleResponse
Nested within `NewsletterResponse`.

| Property | Type | Nullable | Description |
|---|---|---|---|
| `id` | GUID | No | Public article identifier |
| `author` | string | No | Article author |
| `title` | string | No | Article title |
| `content` | string | No | Article content |
| `publicationTimestampUtc` | DateTime | No | Article publication timestamp in UTC |

Example:
```json
{
  "date": "2026-11-04",
  "article": {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "author": "Jane Doe",
    "title": "Example Article",
    "content": "Example article content.",
    "publicationTimestampUtc": "2026-11-04T10:30:00Z"
  }
}
```

##### Internal Flows
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/newsletter-service-flow-dark.png">
  <img alt="Newsletter flow controller" src="./docs/figures/newsletter-service-flow-light.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/newsletter-service-flow-rabbitmq-dark.png">
  <img alt="Newsletter flow message queue" src="./docs/figures/newsletter-service-flow-rabbitmq-light.png">
</picture>

#### ArticleQueue
Handles asynchronous communication between PublisherService, ArticleService, and NewsletterService using RabbitMQ.

PublisherService publishes `ArticlePublished` events to the `article.published` fanout exchange, which distributes the events to separate queues for ArticleService and NewsletterService.

| Exchange | Type | Consumer | Queue |
|---|---|---|---|
| `article.published` | Fanout | ArticleService | `article.article-published` |
| `article.published` | Fanout | NewsletterService | `newsletter.article-published` |

The `ArticlePublished` event contains:
```json
{
  "articleId": "guid",
  "author": "string",
  "title": "string",
  "content": "string",
  "publicationTimestampUtc": "datetime",
  "continent": "string"
}
```

### Caching
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/cache-container-diagram-dark.png">
  <img alt="Container view" src="./docs/figures/cache-container-diagram-light.png">
</picture>
<br><br><br>

Prometheus is used to collect and store cache metrics. Grafana queries Prometheus to visualize the metrics in a dashboard.<br><br>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/cache-metrics-dark.png">
  <img alt="Cache metrics" src="./docs/figures/cache-metrics-light.png">
</picture>
<br><br>

A Grafana dashboard displays cache hits, misses, and hit ratios for both caches, including a comparison of their hit ratios over time.<br><br>
<picture>
  <img alt="Grafana dashboard" src="./docs/figures/grafana-dashboard.png">
</picture>

#### ArticleCache
Periodic offline caching. The cache stores global articles published within the last 14 days. Articles older than 14 days are removed from the cache.

##### High-Level Overview of Cache Refresh
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-cache-refresh-dark.png">
  <img alt="Article cache refresh" src="./docs/figures/article-cache-refresh-light.png" width="220">
</picture>

##### High-Level Overview of Cache Retrieval
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-cache-retrieval-dark.png">
  <img alt="Article cache retrieval" src="./docs/figures/article-cache-retrieval-light.png" width="220">
</picture>

##### Offline Caching
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/articles-offline-caching-dark.png">
  <img alt="Offline caching of articles" src="./docs/figures/articles-offline-caching-light.png">
</picture>

##### Retrieval of Articles
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/article-cache-retrieval-low-level-dark.png">
  <img alt="Article cache retrieval" src="./docs/figures/article-cache-retrieval-low-level-light.png">
</picture>

#### CommentCache
Cache-on-miss approach. The cache stores comments for up to 30 recently accessed articles. An LRU (Least Recently Used) algorithm is used to evict the least recently accessed entries when the cache reaches its capacity.

##### High-Level Overview of Cache Retrieval, Population, and Eviction
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-cache-retrieval-dark.png">
  <img alt="Comment cache retrieval, population, and eviction" src="./docs/figures/comment-cache-retrieval-light.png" width="500">
</picture>

##### High-Level Overview of Cache Invalidation
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-cache-invalidation-dark.png">
  <img alt="Comment cache invalidation" src="./docs/figures/comment-cache-invalidation-light.png" width="220">
</picture>

##### Retrieval of Comments: Cache Hit
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-cache-hit-dark.png">
  <img alt="Comment cache hit" src="./docs/figures/comment-cache-hit-light.png" width="500">
</picture>

##### Retrieval of Comments: Cache Miss
> Note: Step 1 of this diagram takes place after the first three steps of the Cache Hit diagram.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-cache-miss-dark.png">
  <img alt="Comment cache miss" src="./docs/figures/comment-cache-miss-light.png">
</picture>

##### Cache Invalidation
> Note: In this diagram, `<operation>` represents either `Get`, `Update`, or `Delete`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/comment-cache-invalidation-low-level-dark.png">
  <img alt="Comment cache invalidation" src="./docs/figures/comment-cache-invalidation-low-level-light.png" width="700">
</picture>

### Subscription Management
Management and storage of newsletter subscribers, including asynchronous notification of new subscriptions.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/subscription-management-container-diagram-dark.png">
  <img alt="Container view" src="./docs/figures/subscription-management-container-diagram-light.png" width="500" >
</picture>

##### Fault Isolation and Release Toggle
SubscriberService operates independently of NewsletterService and maintains its own database. Communication between the services uses HTTP for subscriber retrieval and RabbitMQ for asynchronous notification of new subscriptions.

FeatureHub controls SubscriberService availability through a release toggle. Disabling SubscriberService does not require restarting or redeploying the system. NewsletterService handles failed subscriber retrieval requests without affecting unrelated operations.

#### SubscriberService
Manages newsletter subscriptions and publishes events when new subscribers are created.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `POST` | `/Subscribers` | Create a new subscriber | `CreateSubscriberRequest` | 201, 400, 409, 500 |
| `GET` | `/Subscribers` | Retrieve all subscribers | — | 200 |
| `DELETE` | `/Subscribers/{id}` | Delete a subscriber by public ID | — | 204, 400, 404 |

##### Path Parameters
| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | GUID | Yes | Public identifier of the subscriber |

##### Request Bodies

###### CreateSubscriberRequest
Used by `POST /Subscribers`.

| Property | Type | Required | Description |
|---|---|---|---|
| `email` | string | Yes | Subscriber email address (max. 255 characters) |

Example:
```json
{
  "email": "jane@example.com"
}
```

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Subscribers retrieved successfully |
| 201 Created | Subscriber created successfully |
| 204 No Content | Subscriber deleted successfully |
| 400 Bad Request | Request validation or parameter binding failed |
| 404 Not Found | Requested subscriber does not exist |
| 409 Conflict | A subscriber with the specified email already exists |
| 500 Internal Server Error | An unexpected result occurred during subscriber creation |

##### Response Bodies

###### SubscriberResponse
Returned by:
- `POST /Subscribers`
- `GET /Subscribers`

| Property | Type | Nullable | Description |
|---|---|---|---|
| `id` | GUID | No | Public subscriber identifier |
| `email` | string | No | Subscriber email address |
| `subscriptionTimestampUtc` | DateTime | No | Subscription creation timestamp in UTC |

`GET /Subscribers` returns a collection of `SubscriberResponse` objects.

Example:
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "jane@example.com",
  "subscriptionTimestampUtc": "2026-11-04T10:30:00Z"
}
```

A `409 Conflict` response contains the message:
```text
A subscriber with this email already exists.
```

<!-- ##### Internal Flow
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/subscriber-service-flow-dark.png">
  <img alt="Subscriber flow" src="./docs/figures/subscriber-service-flow-light.png">
</picture> -->


#### SubscriberDatabase
Stores subscribers. Contains `subscribers` table.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/subscriber-database-dark.png">
  <img alt="Subscribers table" src="./docs/figures/subscriber-database-light.png" width="300" >
</picture>

#### SubscriberQueue
Handles asynchronous communication between SubscriberService and NewsletterService using RabbitMQ.

SubscriberService publishes `SubscriberCreated` events to the `subscriber.created` fanout exchange, which distributes the events to NewsletterService's queue for processing welcome emails.

| Exchange | Type | Consumer | Queue |
|---|---|---|---|
| `subscriber.created` | Fanout | NewsletterService | `newsletter.subscriber-created` |

The `SubscriberCreated` event contains:

```json
{
  "email": "string"
}
```

#### NewsletterService
Extended to retrieve subscribers from SubscriberService through HTTP and consume `SubscriberCreated` events through RabbitMQ.

##### API Endpoints
| Method | Endpoint | Description | Request Body | Responses |
|---|---|---|---|---|
| `GET` | `/Newsletters/subscribers` | Retrieve subscribers from SubscriberService | — | 200, 404 |

##### HTTP Responses
| Status | Description |
|---|---|
| 200 OK | Subscribers retrieved successfully |
| 404 Not Found | SubscriberService is disabled |

##### Response Bodies

###### SubscriberResponse
Returned by `GET /Newsletters/subscribers`.

| Property | Type | Nullable | Description |
|---|---|---|---|
| `email` | string | No | Subscriber email address |

The endpoint returns a collection of `SubscriberResponse` objects.

Example:
```json
[
  {
    "email": "jane@example.com"
  },
  {
    "email": "john@example.com"
  }
]
```

##### Welcome Emails
NewsletterService consumes `SubscriberCreated` events and simulates sending welcome emails through logging.

<!-- ##### Internal Flows
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/newsletter-service-flow-dark-2.png">
  <img alt="Newsletter flow controller" src="./docs/figures/newsletter-service-flow-light-2.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/newsletter-service-flow-rabbitmq-dark-2.png">
  <img alt="Newsletter flow message queue" src="./docs/figures/newsletter-service-flow-rabbitmq-light-2.png">
</picture> -->

### Sustainability: Green Architecture Framework Tactics

#### Avoid Unnecessary Resources

##### Reduce Bundle Size
A .dockerignore file has been added to exclude unnecessary files from the Docker build context in order to reduce the amount of data transferred during builds.  

For SubscriberService, the build context size was reduced as follows:  
Build context before: 296.19 kB  
Build context after: 3.26 kB  

This is a 98.9% reduction in transferred build context.  

The Docker image size, however, has changed only by 47 bytes, equal to 0.00005%:  
Before: 96.991119 MB  
After: 96.991072 MB  

Therefore, the runtime image for each project was optimized by replacing the standard ASP.NET Core image with a smaller chiseled image.

Before:
```bash
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:a04d1c1d2d26119049494057d80ea6cda25bbd8aef7c444a1fc1ef874fd3955b
```

After:
```bash
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
```

For SubscriberService, this reduced the Docker image size by an additional 39.89 MB, equal to 41.13%:  
Before: 96.991072 MB  
After: 57.098069 MB

These optimizations reduce the amount of data transferred during builds and deployments, as well as the storage required for Docker images.

##### Reduce Network Package Size
ArticleService contains functionality to retrieve a random article published on a specified date. Previously, the repository retrieved all articles published on that date, after which the service randomly selected one of them. This could result in retrieving a large number of articles unnecessarily, increasing the amount of data transferred between ArticleDatabase and ArticleService.

Previously, the repository method was implemented as follows:
```csharp
public async Task<IReadOnlyList<Article>> GetByDateAsync(Continent continent, DateOnly publicationDate, CancellationToken ct)
{
    await using var context = _contextFactory.Create(continent);

    var start = publicationDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    var end = start.AddDays(1);

    return await context.Articles
        .Where(a =>
            a.PublicationTimestampUtc >= start && 
            a.PublicationTimestampUtc < end)
        .ToListAsync(ct);
}
```

The service then selected one random article from the retrieved collection:
```csharp
public async Task<ArticleResponse?> GetArticleByDateAsync(Continent continent, DateOnly publicationDate, CancellationToken ct)
{
    using var activity = _activitySource.StartActivity("GetArticleByDate");

    var articles = await _repository.GetByDateAsync(continent, publicationDate, ct);

    if (articles.Count == 0) return null;

    var article = articles[Random.Shared.Next(articles.Count)];

    return article.ToResponse();
}
```

This has been optimized by moving the random selection into the database query, so only one article is retrieved and transferred to ArticleService:
```csharp
public async Task<Article?> GetRandomByDateAsync(Continent continent, DateOnly publicationDate, CancellationToken ct)
{
    await using var context = _contextFactory.Create(continent);

    var start = publicationDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    var end = start.AddDays(1);

    return await context.Articles
        .AsNoTracking()
        .Where(a =>
            a.PublicationTimestampUtc >= start && 
            a.PublicationTimestampUtc < end)
        .OrderBy(a => EF.Functions.Random())
        .FirstOrDefaultAsync(ct);
}
```

The service method has consequently been simplified:
```csharp
public async Task<ArticleResponse?> GetArticleByDateAsync(Continent continent, DateOnly publicationDate, CancellationToken ct)
{
    using var activity = _activitySource.StartActivity("GetArticleByDate");

    var article = await _repository.GetRandomByDateAsync(continent, publicationDate, ct);

    return article?.ToResponse();
}
```

The original and optimized queries were compared using PostgreSQL's `EXPLAIN (ANALYZE, BUFFERS)` and `pg_column_size()`, with 110 articles published on the specified date.

| Measurement | Before | After |
|---|---|---|
| Articles returned | 110 | 1 |
| Approximate data size | 12,952 bytes | 117 bytes |
| Median execution time | 0.147 ms | 0.448 ms |
| Shared buffer hits | 4 | 4 |

The median execution times were calculated from six executions of each query, excluding the first execution as a warm-up.

The optimization reduced the approximate amount of returned data from 12,952 bytes to 117 bytes, equal to a 99.1% reduction.

However, the median database execution time increased from 0.147 ms to 0.448 ms since PostgreSQL still processes the matching articles and additionally performs the random selection.

The data sizes represent approximate row sizes rather than actual network traffic, and the measurements were performed on a relatively small dataset.

#### Utilize an Efficient Technology

###### Use Efficient Databases
> Note: The GAF description of this tactic focuses more on the database technology itself, whereas this optimization concerns how EF Core handles the data retrieved from the database.

Usage of AsNoTracking() has been introduced for read-only operations in repository methods. This prevents EF Core from tracking entities that will not be modified, reducing unnecessary memory usage and processing overhead.

Updated repository methods include:
1. ArticleRepository:
  - GetRecentAsync
  - GetByPublicIdAsync
  - GetRandomByDateAsync
2. CommentRepository:
  - GetByArticleIdAsync
  - GetByPublicIdAsync
3. DraftRepository:
  - GetByPublicIdAsync
4. ProfanityRepository:
  - GetAllTermsAsync
5. SubscriberRepository:
  - GetByPublicIdAsync
  - GetSubscribersAsync

The performance impact of `AsNoTracking()` was evaluated using `SubscriberRepository.GetSubscribersAsync()`, retrieving 100 subscribers.

| Measurement | Before | After |
|---|---|---|
| Subscribers retrieved | 100 | 100 |
| Median execution time | 1.942 ms | 1.448 ms |

The median execution times were calculated from nine executions of each version, excluding the first execution as a warm-up.

The optimization reduced the median execution time by approximately 25.4%.

However, the measurements were performed on a relatively small dataset, and the execution times varied between runs.

##### Use Efficient Algorithms
Previously, `ArticleCacheRefreshWorker` retrieved all global articles published within the last 14 days every 5 minutes, regardless of whether they had changed, even though cached articles do not expire until 14 days after publication. This resulted in unnecessary database retrievals and Redis writes.

The repository method was originally implemented as follows:
```csharp
public async Task<IReadOnlyList<Article>> GetRecentAsync(Continent continent, DateTime fromUtc, CancellationToken ct)
{
    await using var context = _contextFactory.Create(continent);

    return await context.Articles
        .AsNoTracking()
        .Where(a => a.PublicationTimestampUtc >= fromUtc)
        .ToListAsync(ct);
}
```

It has been optimized to retrieve only articles published or updated since the previous refresh, while still restricting results to articles published within the last 14 days:
```csharp
    public async Task<IReadOnlyList<Article>> GetRecentAsync(
        Continent continent,
        DateTime fromUtc,
        DateTime updatedSinceUtc,
        CancellationToken ct)
    {
        await using var context = _contextFactory.Create(continent);

        return await context.Articles
            .AsNoTracking()
            .Where(a =>
                a.PublicationTimestampUtc >= fromUtc &&
                (a.PublicationTimestampUtc >= updatedSinceUtc ||
                 a.LastUpdatedTimestampUtc >= updatedSinceUtc))
            .ToListAsync(ct);
    }
```

Previously, `ArticleCacheRefreshWorker` refreshed all retrieved articles:
```csharp
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IArticleRepository>();
            var cache = scope.ServiceProvider.GetRequiredService<IArticleCache>();

            var fromUtc = DateTime.UtcNow.AddDays(-14);

            var articles = await repository.GetRecentAsync(Continent.Global, fromUtc, ct);

            foreach (var article in articles) await cache.SetAsync(article, ct);

            await Task.Delay(TimeSpan.FromMinutes(5), ct);
        }
    }
```

The worker now tracks the previous refresh time and uses it to retrieve only new or updated articles:
```csharp
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        DateTime? lastRefreshUtc = null;

        while (!ct.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;

            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<IArticleRepository>();
            var cache = scope.ServiceProvider.GetRequiredService<IArticleCache>();

            var fromUtc = DateTime.UtcNow.AddDays(-14);
            var updatedSinceUtc = lastRefreshUtc ?? fromUtc;

            var articles = await repository.GetRecentAsync(Continent.Global, fromUtc, updatedSinceUtc, ct);

            foreach (var article in articles) await cache.SetAsync(article, ct);

            lastRefreshUtc = now;

            await Task.Delay(TimeSpan.FromMinutes(5), ct);
        }
    }
```

The first refresh still retrieves all relevant articles, while subsequent refreshes retrieve only newly published or updated articles. This reduces entity materialization and unnecessary data transfer, which also aligns with the GAF tactic `Avoid Unnecessary Resources: Reduce Network Package Size`.

#### Fetch Data from the Proximity: Cache Data Closer to the User
Introduces an in-memory cache for ProfanityService, which is used by CommentService when processing comments. Previously, every filtering request retrieved all profanity terms from the database and created a new HashSet for comparison. By using IMemoryCache, the profanity terms are instead stored directly in the application's memory, avoiding repeated database queries and network communication between ProfanityService and ProfanityDatabase.

Previously, ProfanityFilterService retrieved all profanity terms from the database for every filtering request:
```csharp
public class ProfanityFilterService : IProfanityFilterService
{
    private readonly IProfanityRepository _repository;

    public ProfanityFilterService(IProfanityRepository repository)
    {
        _repository = repository;
    }

    public async Task<FilterContentResponse> FilterContentAsync(FilterContentRequest request, CancellationToken ct)
    {
        var profanities = await _repository.GetAllTermsAsync(ct);

        var profanitySet = profanities.ToHashSet(StringComparer.OrdinalIgnoreCase);
        
        var filteredContent = Regex.Replace(
            request.Content,
            @"\b[\p{L}']+\b",
            match => profanitySet.Contains(match.Value)
                ? new string('*', match.Value.Length)
                : match.Value);

        return new FilterContentResponse { Content = filteredContent };
    }
}
```

Now, ProfanityFilterService retrieves the profanity terms through ProfanityCache:
```csharp
public class ProfanityFilterService : IProfanityFilterService
{
    private readonly IProfanityCache _cache;

    public ProfanityFilterService(IProfanityCache cache)
    {
        _cache = cache;
    }

    public async Task<FilterContentResponse> FilterContentAsync(FilterContentRequest request, CancellationToken ct)
    {
        var profanities = await _cache.GetTermsAsync(ct);
        
        var filteredContent = Regex.Replace(
            request.Content,
            @"\b[\p{L}']+\b",
            match => profanities.Contains(match.Value)
                ? new string('*', match.Value.Length)
                : match.Value);

        return new FilterContentResponse { Content = filteredContent };
    }
}
```

The new ProfanityCache retrieves the terms from the database when they are not already cached and stores them in memory for subsequent requests:
```csharp
namespace ProfanityService.Caching;

public class ProfanityCache : IProfanityCache
{
    private const string CacheKey = "profanities";

    private readonly IMemoryCache _cache;
    private readonly IProfanityRepository _repository;

    public ProfanityCache(IMemoryCache cache, IProfanityRepository repository)
    {
        _cache = cache;
        _repository = repository;
    }

    public async Task<HashSet<string>> GetTermsAsync(CancellationToken ct)
    {
        return (await _cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            var profanities = await _repository.GetTermsAsync(ct);

            return profanities.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }))!;
    }
}
```

The profanity dictionary is cached without an expiration because its contents rarely change. When the database is updated, ProfanityService must be restarted to reload the dictionary. This is considered acceptable because updating the profanity terms is treated as an occasional maintenance task rather than a regular operation.

By caching the profanity dictionary directly in ProfanityService’s memory, the data is stored closer to where it is processed. This avoids repeated database queries and network communication, reducing the resources required for filtering comments.

## CI/CD Pipeline
The CI/CD pipelines follow the same workflow to automatically build and publish versioned Docker images to GitHub Container Registry.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/figures/ci-cd-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="./docs/figures/ci-cd-light.png">
  <img alt="CI/CD pipeline" src="./docs/figures/ci-cd-light.png">
</picture>

CI/CD pipelines exist for:
- ArticleService
- CommentService
- DraftService
- NewsletterService
- ProfanityService
- PublisherService
- SubscriberService

## Running the System with Docker Swarm
> Run the following commands from the project root

### Configuration
> Configure the SubscriberServiceEnabled release toggle in FeatureHub and use its SDK key to connect SubscriberService and NewsletterService.

Copy `.env.tpl` to `.env`:
```bash
cp .env.tpl .env
```

Replace the placeholder value with the FeatureHub SDK key.

### Export Configuration
> Export the environment variables for Docker Swarm deployment.

```bash
set -a
source .env
set +a
```

### Build Service Images
```bash
docker build -t article-service:latest -f ArticleService/Dockerfile .
docker build -t comment-service:latest -f CommentService/Dockerfile .
docker build -t draft-service:latest -f DraftService/Dockerfile .
docker build -t newsletter-service:latest -f NewsletterService/Dockerfile .
docker build -t profanity-service:latest -f ProfanityService/Dockerfile .
docker build -t publisher-service:latest -f PublisherService/Dockerfile .
docker build -t subscriber-service:latest -f SubscriberService/Dockerfile .
```

### Initialize Docker Swarm
```bash
docker swarm init
```

### Deploy Compose File as a Swarm Stack
```bash
docker stack deploy -c docker-compose.yml happy-headlines
```

## Inspecting and Verifying the Project
### View Nodes
```bash
docker node ls
```

### View Services
```bash
docker stack services happy-headlines
```

### View Containers
```bash
docker ps
```

### View Service Replicas
```bash
docker service ps happy-headlines_<service>
```

### Verify Tables
```bash
docker exec -it <container-id> psql -U happy-headlines -d <database> -c "\dt"
```

### Verify Data
```bash
docker exec -it <container-id> psql -U happy-headlines -d <database> -c "SELECT * FROM <table>;"
```

### Access Infrastructure Dashboards
| Dashboard | Address |
|---|---|
| FeatureHub | `http://localhost:9000` |
| Seq | `http://localhost:80` |
| RabbitMQ Management | `http://localhost:15672` |
| Prometheus | `http://localhost:9090` |
| Grafana | `http://localhost:3000` |

#### Access Aspire Dashboard
```bash
docker service logs happy-headlines_aspire-dashboard 2>&1 | grep 'login?t='
```

## Stopping the Project
### Stop Stack
```bash
docker stack rm happy-headlines
```

### Delete Persistent Volumes
> Warning: Deleting persistent volumes permanently removes their stored data.

The following command deletes the persistent volumes used by the databases, RabbitMQ, and Seq, including database records, queued messages, and stored logs.

```bash
docker volume rm \
  happy-headlines_seq-data \
  happy-headlines_rabbitmq-data \
  happy-headlines_subscriber-database-data \
  happy-headlines_draft-database-data \
  happy-headlines_profanity-database-data \
  happy-headlines_comment-database-data \
  happy-headlines_article-database-africa-data \
  happy-headlines_article-database-antarctica-data \
  happy-headlines_article-database-asia-data \
  happy-headlines_article-database-europe-data \
  happy-headlines_article-database-north-america-data \
  happy-headlines_article-database-oceania-data \
  happy-headlines_article-database-south-america-data \
  happy-headlines_article-database-global-data 
```

FeatureHub configuration is stored separately. Deleting its persistent volume removes all configured applications, environments, feature flags, and service accounts.

```bash
docker volume rm \
  happy-headlines_featurehub-h2-data
```

### Leave Docker Swarm
```bash
docker swarm leave --force
```