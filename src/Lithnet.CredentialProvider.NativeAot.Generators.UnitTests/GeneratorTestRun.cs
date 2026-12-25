using Microsoft.CodeAnalysis;

namespace Lithnet.CredentialProvider.NativeAot.Generators.UnitTests
{
    internal sealed class GeneratorTestRun
    {
        public GeneratorTestRun(Compilation outputCompilation, GeneratorDriverRunResult runResult)
        {
            this.OutputCompilation = outputCompilation;
            this.RunResult = runResult;
        }

        public Compilation OutputCompilation { get; }

        public GeneratorDriverRunResult RunResult { get; }
    }
}