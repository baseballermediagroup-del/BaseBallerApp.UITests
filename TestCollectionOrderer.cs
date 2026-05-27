using Xunit;
using Xunit.Abstractions;

namespace BaseBallerApp.UITests;

public class TestCollectionOrderer : ITestCollectionOrderer
{
    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> testCollections)
        => testCollections.OrderBy(c => c.DisplayName);
}
