## Memory Cache vs. Redis Cache Performance Comparison in ASP.NET Core MVC

![](images/comparison.png)

Project Purpose
The goal of this project is to measure and compare the request-response time variations in an ASP.NET Core MVC application under three different scenarios: without caching, using Memory Cache, and using Redis Cache.

In real-world applications, querying the database for every single request leads to performance degradation. This project quantifies the impact of different caching strategies on performance in milliseconds (ms).

### Technologies Used
* ASP.NET Core MVC (.NET 8)

* Entity Framework Core

* SQL Server

* IMemoryCache (In-Memory Caching)

* IDistributedCache (Redis Caching)

* StackExchange.Redis

* Stopwatch (For precise performance measurement)

Project Structure
The project consists of a simple Product table. Data is retrieved from SQL Server and tested across three different scenarios:

**No Cache:** Direct SQL retrieval.

**Memory Cache:** Local application memory retrieval.

**Redis Cache:** Distributed cache retrieval.

All scenarios use the same dataset to ensure a fair performance comparison.

Scenarios Detailed
* 1️⃣ No Cache (Baseline)
In this scenario, every request hits the database directly.

Endpoint: /no-cache

Process: Reads the Products table via Entity Framework.

Measurement: Time is captured using Stopwatch.

Goal: To establish a baseline response time for the system without optimization.

* 2️⃣ Memory Cache
Data is stored in the RAM of the web server.

Endpoint: /memory

Process: On the first request, data is fetched from SQL and written to Memory Cache. Subsequent requests read directly from RAM.

Goal: To measure the fastest possible caching method within a single application instance.

* 3️⃣ Redis Cache
Data is stored on an external Redis server.

Endpoint: /redis

Process: On the first request, data is fetched from SQL and serialized into Redis. Subsequent requests fetch data from the Redis server.

Goal: To observe the performance of a distributed cache solution, which introduces slight network latency but offers scalability.

View (Index Page)
The Index page provides a visual dashboard displaying:

The timestamp stored in the cache.

The duration (in ms) of the operation.

While the Index page is for visual comparison, the most accurate performance metrics are obtained via the API endpoints.

Cache Invalidation
To prevent "stale data" when a new product is added:

The Memory Cache is cleared.

The Redis Cache is removed. This logic is implemented in the Create method, ensuring data consistency between the database and the cache.

Conclusion
Based on the tests:

**Slowest:** SQL Query (No Cache)

**Fastest:** Memory Cache

**Balanced:** Redis Cache

**Key Takeaway:** While Memory Cache offers the lowest latency, it is limited to a single server. Redis Cache, despite slight network overhead, is the superior solution for distributed systems and scalable architectures.