using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text.Json;
using Cache_Example2.Data;
using Cache_Example2.Models;

public class HomeController : Controller
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache _distributedCache;
    private readonly AppDbContext _context;

    public HomeController(
        IMemoryCache memoryCache,
        IDistributedCache distributedCache,
        AppDbContext context)
    {
        _memoryCache = memoryCache;
        _distributedCache = distributedCache;
        _context = context;
    }

    // ===================== VIEW =====================
    // görsel karþýlaþtýrma sayfasý
   public async Task<IActionResult> Index()
    {

        // ---------- NO CACHE (SQL) ----------
        var sqlSw = Stopwatch.StartNew(); // Stopwatch:  kodun çalýþma süresini ölçmek için kullanýlan .NET sýnýfý

        // veritabanýndan veri çekme
        var products = await _context.Products
            .AsNoTracking()
            .ToListAsync();

        sqlSw.Stop(); // kronometreyi durdur

        ViewBag.SqlMs = sqlSw.ElapsedMilliseconds;

        // ---------- MEMORY CACHE ----------
        // her seferinde veritabanýna gitmek yerine veriyi hafýzadan çok daha hýzlý þekilde çekmeyi amaçlar
        var memorySw = Stopwatch.StartNew();

        string memoryKey = "memory-time"; // verinin bellekteki etiketi
        if (!_memoryCache.TryGetValue(memoryKey, out DateTime memoryTime)) // bu etikete sahip bir veri RAM'de var mý?
        {
            memoryTime = DateTime.Now;
            _memoryCache.Set(memoryKey, memoryTime, TimeSpan.FromSeconds(10));
        }

        memorySw.Stop();
        ViewBag.MemoryTime = memoryTime;
        ViewBag.MemoryMs = memorySw.ElapsedMilliseconds;

        // ---------- REDIS CACHE ----------
        var redisSw = Stopwatch.StartNew();

        string redisKey = "redis-time";
        DateTime redisTime;

        var redisData = await _distributedCache.GetStringAsync(redisKey);
        if (redisData == null)
        {
            redisTime = DateTime.Now;
            await _distributedCache.SetStringAsync(
                redisKey,
                JsonSerializer.Serialize(redisTime),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                });
        }
        else
        {
            redisTime = JsonSerializer.Deserialize<DateTime>(redisData);
        }

        redisSw.Stop();
        ViewBag.RedisTime = redisTime;
        ViewBag.RedisMs = redisSw.ElapsedMilliseconds;

        return View();
    }





    // ===================== NO CACHE =====================
    [HttpGet("no-cache")]
    public async Task<IActionResult> NoCache()
    {
        var sw = Stopwatch.StartNew();

        var products = await _context.Products
            .AsNoTracking()
            .ToListAsync();

        sw.Stop();

        return Ok(new
        {
            Source = "SQL",
            TimeMs = sw.ElapsedMilliseconds,
            Count = products.Count
        });
    }

    // ===================== MEMORY CACHE =====================
    [HttpGet("memory")]
    public async Task<IActionResult> MemoryCacheTest()
    {
        var sw = Stopwatch.StartNew();
        string key = "products-memory";

        if (!_memoryCache.TryGetValue(key, out List<Product> products))
        {
            products = await _context.Products.AsNoTracking().ToListAsync();
            _memoryCache.Set(key, products, TimeSpan.FromMinutes(1));
        }

        sw.Stop();

        return Ok(new
        {
            Source = "MemoryCache",
            TimeMs = sw.ElapsedMilliseconds,
            Count = products.Count
        });
    }

    // ===================== REDIS CACHE =====================
    [HttpGet("redis")]
    public async Task<IActionResult> RedisCacheTest()
    {
        var sw = Stopwatch.StartNew();
        string key = "products-redis";

        var cached = await _distributedCache.GetStringAsync(key);
        List<Product> products;

        if (cached == null)
        {
            products = await _context.Products.AsNoTracking().ToListAsync();
            await _distributedCache.SetStringAsync(
                key,
                JsonSerializer.Serialize(products),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                });
        }
        else
        {
            products = JsonSerializer.Deserialize<List<Product>>(cached)!;
        }

        sw.Stop();

        return Ok(new
        {
            Source = "Redis",
            TimeMs = sw.ElapsedMilliseconds,
            Count = products.Count
        });
    }

    // ===================== CACHE INVALIDATION =====================
    
    // veritabanýna yeni bir veri eklendiðinde sistemin tutarlý kalmasýný saðlar
    [HttpPost]
    public async Task<IActionResult> Create(Product product)
    {
        _context.Products.Add(product); // Gelen yeni ürün bilgisini veritabaný sýrasýna ekler
        await _context.SaveChangesAsync();  // deðiþikliði SQL veritabanýna kalýcý kaydeder

        _memoryCache.Remove("products-memory");  // Sunucunun RAM'indeki eski ürünler listesini siler
        await _distributedCache.RemoveAsync("products-redis"); // Redis üzerindeki eski ürün listesini siler

        return Ok();
    }
}
