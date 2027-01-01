using OrderFlow.Api.Data;
using System.Security.Claims;

namespace OrderFlow.Api.Services
{
// Scoped: 1 instance per HTTP request
    public sealed class RequestTracker
    {
        public Guid RequestId { get; } = Guid.NewGuid();
    }

    // Transient: new instance on every DI resolution
    public sealed class GuidGenerator
    {
        public Guid Value { get; } = Guid.NewGuid();
    }

    // Scoped consumer to prove RequestTracker is shared within 1 request while GuidGenerator differs
    public sealed class OrderTrackerConsumer(RequestTracker tracker, GuidGenerator guidGenerator)
    {
        public Guid TrackerId => tracker.RequestId;
        public Guid ConsumerGuid => guidGenerator.Value;
    }

    // Singleton: shared across all requests
    // Deliberately captures Transient GuidGenerator (Experiment 1D) and unsafe mutable int (Experiment 1C)
    public sealed class ApplicationMetrics(
        GuidGenerator capturedTransient,
        IServiceScopeFactory scopeFactory,
        Func<GuidGenerator> guidFactory)
    {
        private int _unsafeCount;
        private int _safeCount;

        // Broken captured once singleton spins up
        public Guid CapturedTransientGuid => capturedTransient.Value;

        // Fix 1: standard, resolve it inside disposible scope
        public Guid GetFreshGuidViaScope()
        {
            using var scope = scopeFactory.CreateScope();
            var fresh = scope.ServiceProvider.GetRequiredService<GuidGenerator>();
            return fresh.Value;
        }

        public string GetUserDataFromFactoryContext()
        {
            var targetTenantId = new Guid("85D49673-ECF4-41C2-AD6E-33B54A7AD6BB");

            using var scope = scopeFactory.CreateScope();
            scope.ServiceProvider.GetRequiredService<TenantContext>().SetTenant(targetTenantId);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var order = db.Orders.FirstOrDefault();

            return order is null ? "No order found" : $"First order: {order.Id}";
        }
        // Fix 2 (Non-disposable stateless Transients only): calls explicit factory delegate
        public Guid GetFreshGuidViaFactory() => guidFactory().Value;

        // Fix 3 (Caller-supplied): avoids resolving DI dependencies inside the Singleton
        public Guid AcceptCallerGuid(GuidGenerator transientFromCaller) => transientFromCaller.Value;

        public int UnsafeCount => _unsafeCount;
        public int SafeCount => _safeCount;

        public int IncrementUnsafe()
        {
            var current = _unsafeCount;
            //Thread.SpinWait(5000); // Exposes non-atomic read-modify-write window
            _unsafeCount = current + 1;
            return _unsafeCount;
        }

        public int IncrementSafe() => Interlocked.Increment(ref _safeCount);

        public void Reset()
        {
            _unsafeCount = 0;
            _safeCount = 0;
        }
    }

    // Transient implementing IDisposable (Experiment 1G)
    public sealed class DisposableTracker : IDisposable
    {
        public Guid Id { get; } = Guid.NewGuid();

        public void Dispose()
        {
            Console.WriteLine($"[DISPOSED] DisposableTracker {Id}");
        }
    }

    // Singleton holding the ROOT IServiceProvider to demonstrate root-resolved disposable leaks (Experiment 1G)
    public sealed class RootServiceLeakDemo(IServiceProvider rootProvider)
    {
        public Guid ResolveTransientFromRoot()
        {
            var tracker = rootProvider.GetRequiredService<DisposableTracker>();
            return tracker.Id;
        }
    }

    // Scoped per-request tenant state
    public sealed class TenantContext
    {
        public Guid TenantId { get; private set; }
        public bool IsResolved => TenantId != Guid.Empty;
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
    }

    // Clean abstraction over IHttpContextAccessor (replaces legacy Thread.CurrentPrincipal)
    public interface ICurrentUserService
    {
        string? UserId { get; }
    }

    public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
    {
        public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.Name)
            ?? accessor.HttpContext?.User.Identity?.Name;
    }
}