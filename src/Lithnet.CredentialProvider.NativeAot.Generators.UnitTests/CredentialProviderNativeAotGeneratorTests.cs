using System.Linq;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.NativeAot.Generators.UnitTests
{
    [TestFixture]
    public class CredentialProviderNativeAotGeneratorTests
    {
        [Test]
        public void PublishAotFalseEmitsNothing()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
using System.Runtime.InteropServices;

namespace Consumer
{
    [Guid(""11111111-2222-3333-4444-555555555555"")]
    public sealed class TestProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }
}", false);

            Assert.That(run.RunResult.Results.Single().GeneratedSources, Is.Empty);
            Assert.That(run.RunResult.Diagnostics, Is.Empty);
        }

        [Test]
        public void PublishAotTrueEmitsInspectableStdcallExports()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
using System.Runtime.InteropServices;

namespace Consumer
{
    [Guid(""11111111-2222-3333-4444-555555555555"")]
    public sealed class TestProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }
}", true);

            string generatedSource = run.RunResult.Results.Single().GeneratedSources.Single().SourceText.ToString();

            Assert.Multiple(() =>
            {
                Assert.That(generatedSource, Does.Contain("EntryPoint = \"DllGetClassObject\""));
                Assert.That(generatedSource, Does.Contain("EntryPoint = \"DllCanUnloadNow\""));
                Assert.That(generatedSource, Does.Contain("typeof(global::System.Runtime.CompilerServices.CallConvStdcall)"));
                Assert.That(generatedSource, Does.Contain("CredentialProviderComServer.GetClassObject<global::Consumer.TestProvider>"));
                Assert.That(generatedSource, Does.Contain("new global::System.Guid(\"11111111-2222-3333-4444-555555555555\")"));
                Assert.That(generatedSource, Does.Contain("CredentialProviderComServer.CanUnloadNow()"));
                Assert.That(GetErrors(run), Is.Empty);
            });
        }

        [Test]
        public void MultipleProvidersUseDeterministicClassNotAvailableDispatch()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
using System.Runtime.InteropServices;

namespace Consumer
{
    [Guid(""BBBBBBBB-2222-3333-4444-555555555555"")]
    public sealed class ZProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }

    [Guid(""AAAAAAAA-2222-3333-4444-555555555555"")]
    internal sealed class AProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
        public AProvider()
        {
        }
    }
}", true);

            string generatedSource = run.RunResult.Results.Single().GeneratedSources.Single().SourceText.ToString();
            int aProviderIndex = generatedSource.IndexOf("GetClassObject<global::Consumer.AProvider>");
            int zProviderIndex = generatedSource.IndexOf("GetClassObject<global::Consumer.ZProvider>");

            Assert.Multiple(() =>
            {
                Assert.That(aProviderIndex, Is.GreaterThanOrEqualTo(0));
                Assert.That(zProviderIndex, Is.GreaterThan(aProviderIndex));
                Assert.That(generatedSource, Does.Contain("if (hresult != ClassNotAvailable)"));
                Assert.That(generatedSource, Does.Contain("private const int ClassNotAvailable = unchecked((int)0x80040111);"));
                Assert.That(GetErrors(run), Is.Empty);
            });
        }

        [Test]
        public void InvalidConcreteProvidersProduceClearDiagnostics()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
using System.Runtime.InteropServices;

namespace Consumer
{
    public sealed class MissingGuidProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }

    [Guid(""not-a-guid"")]
    public sealed class InvalidGuidProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }

    [Guid(""11111111-2222-3333-4444-555555555555"")]
    public sealed class GenericProvider<T> : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }

    [Guid(""22222222-2222-3333-4444-555555555555"")]
    public sealed class InternalConstructorProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
        internal InternalConstructorProvider()
        {
        }
    }
}", true);

            string[] diagnosticIds = run.RunResult.Diagnostics.Select(diagnostic => diagnostic.Id).OrderBy(id => id).ToArray();

            Assert.That(diagnosticIds, Is.EqualTo(new[] { "LCPNA001", "LCPNA002", "LCPNA003", "LCPNA004" }));
            Assert.That(run.RunResult.Diagnostics.All(diagnostic => diagnostic.GetMessage().Contains("PublishAot is true") || diagnostic.Id == "LCPNA002"), Is.True);
            Assert.That(run.RunResult.Results.Single().GeneratedSources, Is.Empty);
        }

        [Test]
        public void ProjectWithoutConcreteProviderProducesDiagnostic()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
namespace Consumer
{
    public abstract class SharedProviderBase : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }
}", true);

            Assert.That(run.RunResult.Diagnostics.Select(diagnostic => diagnostic.Id), Is.EqualTo(new[] { "LCPNA007" }));
            Assert.That(run.RunResult.Results.Single().GeneratedSources, Is.Empty);
        }

        [Test]
        public void InaccessibleProviderAndDuplicateGuidProduceDiagnostics()
        {
            GeneratorTestRun run = GeneratorTestHarness.Run(@"
using System.Runtime.InteropServices;

namespace Consumer
{
    public static class Container
    {
        [Guid(""11111111-2222-3333-4444-555555555555"")]
        private sealed class HiddenProvider : Lithnet.CredentialProvider.CredentialProviderBase
        {
        }
    }

    [Guid(""22222222-2222-3333-4444-555555555555"")]
    public sealed class FirstProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }

    [Guid(""22222222-2222-3333-4444-555555555555"")]
    public sealed class SecondProvider : Lithnet.CredentialProvider.CredentialProviderBase
    {
    }
}", true);

            string[] diagnosticIds = run.RunResult.Diagnostics.Select(diagnostic => diagnostic.Id).OrderBy(id => id).ToArray();

            Assert.That(diagnosticIds, Is.EqualTo(new[] { "LCPNA005", "LCPNA006" }));
            Assert.That(run.RunResult.Diagnostics.Single(diagnostic => diagnostic.Id == "LCPNA006").GetMessage(), Does.Contain("FirstProvider"));
        }

        private static Diagnostic[] GetErrors(GeneratorTestRun run)
        {
            return run.OutputCompilation.GetDiagnostics()
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .ToArray();
        }
    }
}