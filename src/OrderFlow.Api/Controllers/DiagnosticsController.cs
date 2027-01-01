using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrderFlow.Api.Options;
using OrderFlow.Api.Services;

namespace OrderFlow.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/diagnostics")]
public sealed class DiagnosticsController(
    RequestTracker tracker,
    OrderTrackerConsumer consumer,
    GuidGenerator controllerGuid,
    ApplicationMetrics metrics,
    RootServiceLeakDemo rootLeak,
    IOptions<OrderFlowOptions> options) : ControllerBase
{
    [HttpGet("lifetimes")]
    public IActionResult GetLifetimes([FromServices] GuidGenerator callerGuid) => Ok(new
    {
        Scoped_ControllerTracker = tracker.RequestId,
        Scoped_ConsumerTracker = consumer.TrackerId,
        Scoped_Match = tracker.RequestId == consumer.TrackerId,
        Transient_ControllerGuid = controllerGuid.Value,
        Transient_ConsumerGuid = consumer.ConsumerGuid,
        Transient_Distinct = controllerGuid.Value != consumer.ConsumerGuid,
        Singleton_CapturedTransientGuid = metrics.CapturedTransientGuid,
        Singleton_FreshViaScopeFactory = metrics.GetFreshGuidViaScope(),
        Singleton_FreshViaFactory = metrics.GetFreshGuidViaFactory(),
        Singleton_CallerSuppliedGuid = metrics.AcceptCallerGuid(callerGuid),
        UserData_FromFactoryContext = metrics.GetUserDataFromFactoryContext(),
        UserSecretLoaded = !string.IsNullOrEmpty(options.Value.ApiKeySecret)
    });

    [HttpPost("metrics/unsafe")]
    public IActionResult IncrementUnsafe() => Ok(new { count = metrics.IncrementUnsafe() });

    [HttpPost("metrics/safe")]
    public IActionResult IncrementSafe() => Ok(new { count = metrics.IncrementSafe() });

    [HttpGet("metrics")]
    public IActionResult GetMetrics() => Ok(new { metrics.UnsafeCount, metrics.SafeCount });

    [HttpPost("metrics/reset")]
    public IActionResult ResetMetrics()
    {
        metrics.Reset();
        return NoContent();
    }

    [HttpGet("disposable/scoped")]
    public IActionResult ResolveScopedDisposable([FromServices] DisposableTracker dt)
        => Ok(new { resolvedId = dt.Id, mode = "RequestScope (disposes immediately after response)" });

    [HttpGet("disposable/root-leak")]
    public IActionResult ResolveRootDisposable()
        => Ok(new { resolvedId = rootLeak.ResolveTransientFromRoot(), mode = "RootContainer (leaks until app shutdown)" });

    [HttpGet("throw/{kind}")]
    public IActionResult ThrowError(string kind) => kind.ToLowerInvariant() switch
    {
        "validation" => throw new ArgumentException("Order total must be greater than zero."),
        "notfound" => throw new KeyNotFoundException("Order ID does not exist."),
        "conflict" => throw new InvalidOperationException("Order is already shipped."),
        _ => throw new Exception("Simulated SQL password leak: Server=prod;Pwd=SuperSecret123")
    };
}