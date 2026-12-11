using Xunit;

namespace Reveal.Sdk.Dom.Tests
{
    /// <summary>
    /// Tests that capture what the library writes to Trace. Trace.Listeners is global, and many other tests write warnings
    /// to Trace, so these tests run on their own, after the tests that run in parallel.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public class TraceCollection
    {
        public const string Name = "Trace";
    }
}
