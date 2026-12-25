using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lithnet.CredentialProvider.NativeAot.Generators.UnitTests
{
    internal static class GeneratorTestHarness
    {
        private const string LibraryStubs = @"
namespace Lithnet.CredentialProvider
{
    public abstract class CredentialProviderBase
    {
    }
}

namespace Lithnet.CredentialProvider.NativeAot
{
    public static class CredentialProviderComServer
    {
        public static int GetClassObject<TProvider>(System.Guid providerId, System.IntPtr classId, System.IntPtr interfaceId, System.IntPtr result)
        {
            return 0;
        }

        public static int CanUnloadNow()
        {
            return 0;
        }
    }
}";

        public static GeneratorTestRun Run(string consumerSource, bool publishAot)
        {
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
            SyntaxTree[] syntaxTrees =
            {
                CSharpSyntaxTree.ParseText(LibraryStubs, parseOptions),
                CSharpSyntaxTree.ParseText(consumerSource, parseOptions)
            };

            CSharpCompilation compilation = CSharpCompilation.Create(
                "GeneratorConsumer",
                syntaxTrees,
                GetPlatformReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            CredentialProviderNativeAotGenerator generator = new CredentialProviderNativeAotGenerator();
            GeneratorDriver driver = CSharpGeneratorDriver.Create(
                new[] { generator.AsSourceGenerator() },
                additionalTexts: null,
                parseOptions: parseOptions,
                optionsProvider: new TestAnalyzerConfigOptionsProvider(publishAot));

            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);
            return new GeneratorTestRun(outputCompilation, driver.GetRunResult());
        }

        private static IEnumerable<MetadataReference> GetPlatformReferences()
        {
            string trustedPlatformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (string.IsNullOrEmpty(trustedPlatformAssemblies))
            {
                throw new InvalidOperationException("The trusted platform assembly list was not available");
            }

            foreach (string path in trustedPlatformAssemblies.Split(Path.PathSeparator))
            {
                yield return MetadataReference.CreateFromFile(path);
            }
        }
    }
}