using Xunit;

[assembly: TestCollectionOrderer(
    "BaseBallerApp.UITests.TestCollectionOrderer",
    "BaseBallerApp.UITests")]

[assembly: CollectionBehavior(DisableTestParallelization = true)]
