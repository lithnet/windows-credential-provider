using System.Collections.Generic;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Lithnet.CredentialProvider.NativeAot.Generators.UnitTests
{
    internal sealed class TestAnalyzerConfigOptions : AnalyzerConfigOptions
    {
        private readonly IReadOnlyDictionary<string, string> values;

        public TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
        {
            this.values = values;
        }

        public override bool TryGetValue(string key, out string value)
        {
            return this.values.TryGetValue(key, out value);
        }
    }
}