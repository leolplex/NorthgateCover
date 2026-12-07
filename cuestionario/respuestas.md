# Answers

Write each answer under the block with the same id. Decision first, then reasoning. Do not copy the scenario back; use its figures and constraints.

---

## Q01
*About 200 words.*


At first glance, this looks like an indexing issue because the screen remains fast for most customers but becomes slow for those with more than 200,000 orders, I would evaluate a composite index with orders table. However, this is only an initial hypothesis, not a confirmed root cause.

I would start by analyzing application and database logs to understand what changed last Monday. Even without a deployment, I would investigate weekend patching, database maintenance, configuration changes, statistics updates, or any infrastructure updates that could explain the regression.

To validate the hypothesis, I would compare current and previous SQL Server execution plans to identify potential plan regressions. I would also examine logical reads, CPU time, execution duration, wait statistics, blocking, and I/O latency.

Assuming I have a team of three developers, I would divide the investigation:

- **Developer 1:** Query Store, execution plans, statistics, and database health.
- **Developer 2:** Reproduction and benchmarking using different customer sizes.
- **Developer 3:** Application query parameters, pagination, logging, and connection behavior.

My approach would be to isolate the issue and move from the simplest to the most complex solutions. I would prioritize evidence-based, low-risk changes, validate their impact with benchmarks, and avoid unnecessary query rewrites, caching, or infrastructure changes unless the investigation justifies them. The goal is to restore performance before Thursday while minimizing production risk.

---

## Q02
*Write the message itself, 120-200 words.*


Hello operations director,

We are currently experiencing an issue with the document-upload service. Since 14:10 today, approximately 35% of uploads have failed, potentially affecting the 900 field employees who depend on it. This creates a risk for Friday's 17:00 payroll deadline if the required documents are not submitted on time.

Our initial investigation points to a possible storage quote quota limitation. But we have not confirmed the root cause yet.

Our inmemediate next step is to validate this hypothesis and, if supported by the evidence, apply a configuration change that our team can complete in approximately one hour. If this does not resolve the issue, we will scalate a capacity increase request to infraestructure, which typically takes one business day. To speed up this process, we'll need you to help us work through this if our first attempt doesn't go well. Finally, if none of these steps work, we'll have to do it manually, which will take some time, but we'll figure it out.

We are getting an initial resolution within the next two hours, but this is not a confirmed recovery ETA until we validate the cause and the effectiveness of the change.

I will keep you informed of our progress and escalate any risk to Friday's payroll deadline immediately.

---

## Q03
*About 250 words.*

I would choose a **modular monolith using Clean Architecture**, exposed through an API Gateway. Given the five-month deadline, six developers, and one QA engineer, this approach offers a good balance between maintainability, delivery speed, and operational simplicity.

The backend would be organized around business capabilities such as Pricing, Documents, Customers, and Policies, with clear boundaries and responsibilities. Pricing and Document Generation would have stronger isolation because they change weekly, while the remaining modules would evolve independently at a slower pace. I would use a relational database, enforce clear data ownership between modules, and expose APIs through the gateway for both external partners and the SPA. Authentication, authorization, rate limiting, API versioning, and monitoring would be centralized.

**What I give up:** Independent deployment and scaling of individual modules. Changes still require deploying the main application, but this is an acceptable trade-off at this stage.

**What I discard:** A microservices-first approach because it introduces distributed transactions, network failures, service discovery, deployment complexity, and additional operational overhead. With this team size and deadline, those costs could compromise delivery and the 99.9% availability target. I would also avoid event-driven communication by default, introducing messaging only when asynchronous processing provides clear business value.

**What would change my decision?** Significant differences in scaling requirements, independent release cycles, team growth, or the need to isolate failures between business capabilities. If Pricing or Document Generation became performance bottlenecks, I would extract them into independent services incrementally.

The objective is to deliver a reliable, maintainable platform on time without introducing architectural complexity before the business actually needs it.

---

## Q04
*About 200-250 words.*

The biggest problem is the lack of separation of concerns and duplicated business logic. The OrderService has too many responsibilities, making it difficult to test, maintain, and modify safely. However, the most critical issue is discount calculation being implemented in both the backend and frontend. Since these rules change frequently and have already caused production defects, having two sources of truth creates unnecessary inconsistency.

I would refactor incrementally rather than redesign the entire application. In ASP.NET Core, I would extract discount calculations into a dedicated DiscountService, with clearly defined interfaces and unit tests covering business scenarios and edge cases. I would keep order orchestration in an application service, while separating external HTTP integrations into dedicated clients. EF Core persistence would remain behind an appropriate repository or data access abstraction, and email delivery would be handled by a separate service.

In Angular, I would remove discount calculations from OrderPageComponent and treat the backend as the single source of truth. The frontend could display discount estimates returned by the API, while retaining form validation for immediate user feedback.

I would deliberately avoid introducing repositories for every entity or splitting the application into microservices. For a four-person team, that additional complexity would not necessarily provide enough value. I would also tolerate a large component temporarily if it is stable and not actively causing problems.

I would change this approach if deployment frequency, team size, integration complexity, or scaling requirements increased significantly, or if discount rules became sufficiently complex to justify a more specialized domain model.

---

## Q05
*About 250 words.*

I would first start a conversation wuth the Product Owner where we can talk of what is the minimum outcome that allows a supplier to demonstrate that document submission works and moves registration forward? I would also clarify whether the sponsor expects.

I would not commit to the original 34-point story. With a velocity of 30 points and only 8 working days remaining, committing to the entire scope would introduce unnecessary delivery risk.

I would split the story into smaller vertical slices. The first slice would allow a supplier to upload one document through the registration interface, validate basic file requirements, store it securely, and receive confirmation. This provides demonstrable business value at the sprint review.

I would postpone advanced approval workflows, multiple document categories, notifications, and sophisticated retry mechanisms. However, I would not discard essential security controls such as malware scanning. These must be clarified before accepting real supplier documents in production.

**Initial acceptance criteria:**
- A registered supplier can select and upload a document.
- The system accepts only agreed file types and enforces a defined size limit.
- The document is stored securely and associated with the correct supplier.
- The supplier receives confirmation after a successful upload.
- Failed uploads display a meaningful error without creating incomplete records.
- Malware scanning is completed before the document becomes available for further processing.

I would reserve sprint capacity for testing, integration, and unexpected issues rather than filling all 30 points.

I would change the plan if malware scanning, storage infrastructure, or security requirements require substantial integration.

---

## Q06
*About 200-250 words.*

I would first investigate thread-pool starvation and connection-pool exhaustion, rather than CPU or memory pressure. The timing strongly suggests that the new partner integration introduced blocking or excessive concurrency under peak load.
Investigation
I would compare telemetry before and after the release, focusing on:
- ASP.NET Core ThreadPool queue length, worker-thread growth, blocked threads and request duration.
- HTTP connection-pool utilization, socket exhaustion, DNS behavior and HttpClient configuration.
- Partner API latency distribution, timeout rates and concurrent outstanding requests.
- Database connection-pool usage and mapping-layer execution time.
I would correlate these metrics with the five-minute incidents to determine whether slow partner responses are accumulating requests faster than the application can process them.

**Immediate containment**

I would avoid a full rollback because the regulatory change must remain live. Instead:
1. Introduce a feature flag to disable or bypass the partner integration independently.
2. Configure strict outbound timeouts and bounded concurrency.
3. Ensure HttpClient is reused through IHttpClientFactory, avoiding unnecessary socket creation.
4. Add a circuit breaker and controlled fallback where business rules permit.
5. Monitor latency, ThreadPool queues and socket errors during peak traffic.
Postpone or discard

I would postpone broad architectural refactoring, replacing the mapping layer, migrating infrastructure or introducing a new messaging platform. With five developers and a 10-day regulatory deadline, these changes increase risk without addressing the immediate evidence.
What would change my plan?
If disabling the integration does not restore latency, I would investigate database contention, garbage collection, synchronization locks and infrastructure-level connection limits. If telemetry confirms the partner API is the bottleneck, I would prioritize isolation through asynchronous processing or a dedicated integration boundary.

The priority is restoring predictable latency while preserving the regulatory change, then addressing the underlying architectural weaknesses with measurable evidence.

---

## Q07
*Write the message itself, 120-200 words.*

Team,

I agree that our current Angular codebase has become difficult to maintain and that the framework upgrade is overdue. However, I don't support replacing the state management library and upgrading two major framework versions in the next sprint, especially with the major client release only three weeks away.

Combining these changes introduces significant regression risk. We could spend the entire sprint resolving compatibility issues, rewriting existing functionality, and testing integrations instead of delivering and stabilizing the client release. The potential impact on our release commitments outweighs the immediate benefits.

I'd propose a phased approach instead:

1. **Next sprint:** Prioritize release-critical features, fix the most painful state management issues, and add regression tests around critical workflows.
2. **Before release:** Freeze architectural changes and focus on stabilization, performance, and end-to-end testing.
3. **After release:** Schedule a technical spike to evaluate alternative state management libraries and assess the Angular upgrade path, including compatibility, migration effort, and risks.

I want us to address the technical debt, not ignore it.

---

## Q08
*About 200-250 words.*

Assuming it was built with Angular I would adopt NgRx with a feature-based state architecture, introduced incrementally rather than migrating the entire application at once.

The current `BehaviorSubject` services are reasonable for small applications, but as the application grows to 40 screens, shared state managed through independent services becomes harder to coordinate. Stale data suggests inconsistent state ownership and synchronization between screens.

I would centralize genuinely shared state in NgRx:
- **Selected filters:** Shared across order list and dashboard.
- **Selected order:** Managed centrally so changes propagate consistently between list and detail.
- **Notification counter:** Updated through NgRx actions triggered by server push events, using effects for side effects.

I would organize the store by business feature, using actions, reducers, selectors, and effects. Components would dispatch actions and consume selectors rather than directly manipulating shared services.

**What I give up:** NgRx introduces boilerplate, learning overhead, and additional architectural discipline. For two developers, including a junior, this can slow initial development. I would mitigate this with conventions, reusable patterns, typed actions, and documentation.

**What I discard:** I would discard the idea of replacing every `BehaviorSubject` with NgRx. Local component state and isolated, short-lived UI state should remain local. I would also avoid introducing multiple state libraries or maintaining duplicate sources of truth.

**What would change my decision?** If shared state remained limited to a few screens and synchronization problems disappeared after improving service ownership, I would keep lightweight services with clear boundaries. Conversely, if workflows became more complex, with extensive caching, offline support, or optimistic updates, NgRx would become even more valuable.

---

## Q09
*About 250-300 words.*

I would use a Strangler Fig migration strategy, modernizing the monolith incrementally rather than attempting a complete rewrite. A rewrite would introduce excessive risk given the lack of automated tests and the strict downtime requirement.

**1. Assessment and preparation (Months 1–2)**

Document dependencies, database usage, stored procedures, integrations, and production incidents. Introduce centralized logging, monitoring, CI/CD, and automated smoke tests. Add characterization tests around critical business workflows before modifying existing behavior.

**2. Cloud infrastructure (Months 2–3)**

Prepare the cloud environment, networking, security, backups, disaster recovery, and deployment pipelines. Initially deploy the existing application with minimal changes. This validates infrastructure without introducing application-level risk.

**3. Incremental migration (Months 4–8)**

Move the frequently changing business-rules module first, isolating it behind an API. This provides flexibility and reduces coupling. Next, address the incident-prone module after establishing sufficient test coverage. Use an API gateway or routing layer to redirect functionality gradually while keeping rollback possible


---

## Q10
*About 200-250 words.*

I would choose **SQL Server as the primary event store**, using a partitioned relational table with a customer-centric index and a flexible JSON payload.

Each event would contain `EventId`, `CustomerId`, `EventType`, `OccurredAt`, and a JSON payload containing type-specific attributes. This avoids creating 30 different tables or constantly changing the schema. I would create an index on `(CustomerId, OccurredAt DESC)` to optimize the dominant query: retrieving the last 50 events for one customer. I would also partition by date to simplify retention, archival, and maintenance. The nightly report can join events directly with the customer table without cross-database integration.

**What I give up:** JSON attributes are less structured and potentially less efficient to query than relational columns. I also accept that SQL Server will require careful storage and indexing management as the event volume grows.

**What I discard:** I would not choose Cosmos DB initially. Although it supports flexible schemas and customer-based partitioning, it introduces additional operational complexity, cross-store reporting challenges, and potentially unpredictable request-unit costs. I would also avoid one table per event type because it complicates querying and maintenance.

**What would change my decision:** If load testing shows SQL Server cannot meet latency and throughput requirements, or storage costs exceed the budget, I would reconsider Cosmos DB. Its partition key would be `CustomerId`, with throughput and indexing configured according to measured consumption.



---

## Q11
*About 250-300 words.*

I would prioritize **regulatory compliance and privacy**, while protecting API performance through asynchronous processing and controlled data retention.

In ASP.NET Core, I would implement a middleware that captures the minimum required request and response information without blocking the HTTP pipeline. Instead of writing payloads directly to the application logs, the middleware would publish audit events to a durable message broker such as Azure Service Bus or Kafka. A background worker would process and persist them in encrypted, immutable storage, such as Azure Blob Storage with a seven-year retention policy.

I would avoid storing complete payloads by default. Names, national ID numbers, authorization headers, and other sensitive fields should be excluded, masked, or tokenized. I would retain metadata such as timestamp, correlation ID, endpoint, HTTP status, authenticated client identifier, and relevant business transaction references. If the auditor explicitly requires complete request and response bodies, I would negotiate a legally approved, encrypted archival mechanism with strict access controls, rather than keeping duplicate copies in operational logs.

The 300 ms p95 latency target would be protected by keeping archival operations asynchronous, applying bounded queues, monitoring broker availability, and using backpressure rather than allowing unbounded memory consumption. Failed audit publications must not silently disappear; durable buffering, retries, alerts, and reconciliation are essential.

To control infrastructure costs, I would separate operational observability from long-term audit storage, use compression, lifecycle policies, and inexpensive archival tiers. I would also measure actual storage growth before approving the final architecture.


---

## Q12
*About 250 words.*

**1. What I do first**

I would organize a short workshop with the sales director, compliance lead, product owner, and technical team. First, I would clarify the business objective, quantify the impact of delayed approvals, and identify the regulatory or contractual obligations. I would also review historical purchase orders to understand approval patterns, risks, and amounts.

**2. Requirements and proposed solution**

I would not remove approval entirely. Instead, I would propose a risk-based approval workflow:

- Purchase orders below 50,000 can follow an expedited process, with configurable approval rules based on business risk.
- Purchase orders above 50,000 must receive approval from two authorized approvers before execution.
- Every purchase order must maintain an auditable record of its creation, modifications, approvals, rejections, and timestamps.
- Authorized users must not be able to bypass mandatory approval rules.

**Non-functional requirements:**
- Security: role-based access control and separation of duties.
- Auditability: immutable approval history and traceability.
- Performance: standard purchase orders should complete within the same business day.
- Reliability: approval records must not be lost during failures.
- Maintainability: approval thresholds should be configurable without code changes.

**3. What I discard and why**

I would reject the proposed checkbox because it creates a compliance loophole and relies on user discretion rather than enforceable business rules. I would also reject completely removing approvals because it conflicts with the compliance requirement.

**4. What could change my decision**

I would reconsider the workflow if compliance confirms that alternative controls satisfy the regulatory requirements, or if historical data demonstrates that certain low-risk transactions can safely follow automatic approval.

With six team members and three weeks, I would prioritize a minimum viable implementation, automated tests, and stakeholder validation before deployment.


---

## Q13
*Write the note itself, 120-200 words.*

Hello VP of Operations,

I recommend delaying the second partner onboarding by two weeks to implement automated contract tests and a CI/CD pipeline gate.

The last three releases generated four integration defects, consuming approximately 120 support hours. If similar issues occur with the new partner, the business risks additional support costs, operational disruption, and damage to the partner relationship.

The proposed investment is 80 developer hours (two developers over two weeks). This is equivalent to 67% of the support effort already spent resolving defects. Preventing even a significant portion of recurring issues would make this investment worthwhile. Additionally, automated contract tests will provide reusable protection as more partners join the platform, reducing long-term integration costs.

Launching on the original date avoids the immediate delay but increases exposure to defects that could affect both existing integrations and the new partner.

Please approve the two-week onboarding delay and allocate two developers to implement the automated tests and pipeline gate, or explicitly accept the additional operational risk of proceeding on the original date.

My recommendation is to prioritize platform reliability before expanding partner connectivity.


---

## Q14
*About 200 words.*

I would first profile the screen using Chrome DevTools Performance and Angular DevTools to identify whether the freeze comes from change detection, DOM rendering, WebSocket event processing, or the custom pipe. I would reproduce the issue with 800 orders and measure CPU usage, scripting time, and rendering time before changing the architecture.

**Changes for Friday:**

1. Add `trackBy` to `*ngFor` using the order ID to prevent unnecessary DOM destruction and recreation.
2. Implement `ChangeDetectionStrategy.OnPush` where feasible, ensuring WebSocket updates use immutable data or targeted change notifications.
3. Review the custom relative-time pipe. Make it pure and avoid recalculating every row on every change detection cycle. Update displayed times through a controlled timer.
4. Optimize WebSocket handling by batching updates and avoiding unnecessary updates to unchanged orders.

**Postpone or discard:**

I would postpone virtual scrolling, WebSocket architecture changes, and state-management migrations until profiling demonstrates they are necessary. These introduce regression risks that are difficult to justify before Friday.

**What would change my plan?**

If profiling shows DOM rendering is the primary bottleneck, I would prioritize virtual scrolling. If WebSocket events trigger excessive change detection, I would isolate updates and consider running processing outside Angular's zone. If the custom pipe dominates CPU usage, I would prioritize its optimization.

The objective is a measurable performance improvement with minimal changes and regression risk before release.

---

## Q15
*About 250 words.*

### Design Principles in Tension

The main tension is between **DRY (Don't Repeat Yourself)** and **loose coupling**. The shared `Utils` package reduces code duplication but introduces temporal and deployment coupling: a change to one helper can force four independent services to be redeployed.

Other principles involved are **Single Responsibility Principle (SRP)**, **Interface Segregation Principle (ISP)**, and **high cohesion**. A package containing 120 unrelated helpers likely has too many responsibilities and exposes consumers to unnecessary dependencies.

### What I Would Do Now

I would avoid a major refactoring before the release. With seven developers, two weeks of sprint capacity, and a release in three weeks, minimizing delivery risk is essential.

First, I would:
1. Analyze the previous outage and identify which services actually depend on the changed methods.
2. Review the package and classify helpers by domain and responsibility.
3. Identify breaking changes and introduce backward-compatible modifications.
4. Add automated unit tests and contract tests around critical shared functionality.
5. Establish semantic versioning and dependency pinning so services can upgrade independently.
6. Communicate ownership and change policies for the shared package.

### What I Would Defer

I would defer splitting all 120 methods into multiple packages, migrating every consumer, and introducing a new architectural pattern. These changes deserve incremental implementation after the release, supported by dependency analysis and regression testing.

### Where I Would Let a Principle Bend

I would temporarily tolerate some duplication rather than force unrelated services to depend on a shared abstraction. DRY is not an absolute rule: a little duplication can be cheaper than tight coupling.

### What Would Change My Approach?

If dependency analysis showed frequent breaking changes, significant maintenance overhead, or repeated production incidents, I would prioritize decomposing the package immediately after the release. Conversely, if most helpers were stable, cohesive, and genuinely shared, I would retain the package while improving versioning and compatibility.

---

## Q16
*Write the message itself, 120-200 words.*

I recommend **not making AI coding assistants mandatory for all developers yet**. Instead, we should continue with a controlled adoption and measure whether they improve actual delivery outcomes.

Our six-week pilot produced mixed results. Developers created 30% more pull requests (proposed code changes), suggesting they could produce code faster. However, review time increased by 25%, meaning the team spent more time checking those changes. Additionally, two defects resulted from AI-generated code that was not properly reviewed. Test coverage, which measures how much of the application is checked automatically, remained unchanged.

These results suggest that AI increases the volume of code produced but has not demonstrated a corresponding improvement in delivery speed or quality. The vendor's promised 40% improvement should therefore not be treated as a proven business benefit.

I propose extending the pilot for another six weeks, with clear requirements for human review and measurements of delivery time, defects, review effort, and quality.