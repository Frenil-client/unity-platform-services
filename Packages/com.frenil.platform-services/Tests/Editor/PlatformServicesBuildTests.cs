using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Tests
{
    public sealed class PlatformServicesBuildTests
    {
        private const string Category = "test-category";

        private interface ITestService : IPlatformService
        {
            IReadOnlyList<IProvider> Providers { get; }
        }

        private sealed class TestProvider : IProvider
        {
            public TestProvider(string id) => ProviderId = id;

            public string ProviderId { get; }

            public Awaitable<Result> InitializeAsync()
            {
                var source = new AwaitableCompletionSource<Result>();
                source.SetResult(Result.Success);
                return source.Awaitable;
            }
        }

        private sealed class TestService : PlatformServiceBase, ITestService
        {
            public TestService(IReadOnlyList<IProvider> providers)
                : base(Ids(providers))
            {
                Providers = providers;
            }

            public IReadOnlyList<IProvider> Providers { get; }

            protected override Awaitable<Result> OnInitializeAsync()
            {
                var source = new AwaitableCompletionSource<Result>();
                source.SetResult(Result.Success);
                return source.Awaitable;
            }

            private static IReadOnlyList<string> Ids(IReadOnlyList<IProvider> providers)
            {
                var ids = new List<string>();
                foreach (var p in providers) ids.Add(p.ProviderId);
                return ids;
            }
        }

        private sealed class UnsupportedTestService : UnsupportedServiceBase, ITestService
        {
            public UnsupportedTestService() : base(Category)
            {
            }

            public IReadOnlyList<IProvider> Providers => Array.Empty<IProvider>();
        }

        private sealed class TestModule : ICategoryModule
        {
            public TestModule(CompositionMode mode) => Mode = mode;

            public string CategoryId => Category;

            public Type ServiceType => typeof(ITestService);

            public CompositionMode Mode { get; }

            public InitPhase Phase => InitPhase.Services;

            public IPlatformService CreateService(IReadOnlyList<IProvider> providers) => new TestService(providers);

            public IPlatformService CreateUnsupported() => new UnsupportedTestService();
        }

        private PlatformServicesProfile _profile;

        [SetUp]
        public void SetUp()
        {
            PlatformServices.ResetForTests();
            ProviderRegistry.Register(Category, "a", ctx => new TestProvider(ctx.ProviderId));
            ProviderRegistry.Register(Category, "b", ctx => new TestProvider(ctx.ProviderId));
            _profile = ScriptableObject.CreateInstance<PlatformServicesProfile>();
        }

        [TearDown]
        public void TearDown()
        {
            CategoryRegistry.Unregister(Category);
            ProviderRegistry.Unregister(Category, "a");
            ProviderRegistry.Unregister(Category, "b");
            PlatformServices.ResetForTests();
            UnityEngine.Object.DestroyImmediate(_profile);
        }

        [Test]
        public void Build_UsesProfileOrder()
        {
            CategoryRegistry.Register(new TestModule(CompositionMode.Priority));
            _profile.SetProviders(Category, new[] { new ProviderEntry("b"), new ProviderEntry("a") });

            PlatformServices.Build(_profile);
            var service = PlatformServices.Get<ITestService>();

            Assert.IsTrue(service.IsSupported);
            CollectionAssert.AreEqual(new[] { "b", "a" }, service.ActiveProviders);
        }

        [Test]
        public void Build_NoProviderInProfile_GivesUnsupportedNotNull()
        {
            CategoryRegistry.Register(new TestModule(CompositionMode.Priority));

            PlatformServices.Build(_profile);
            var service = PlatformServices.Get<ITestService>();

            Assert.IsNotNull(service);
            Assert.IsFalse(service.IsSupported);
        }

        [Test]
        public void Build_OnlyUnregisteredProviders_GivesUnsupported()
        {
            CategoryRegistry.Register(new TestModule(CompositionMode.Priority));
            _profile.SetProviders(Category, new[] { new ProviderEntry("missing") });

            PlatformServices.Build(_profile);

            Assert.IsFalse(PlatformServices.Get<ITestService>().IsSupported);
        }

        [Test]
        public void Build_SingleMode_UsesFirstOnly()
        {
            CategoryRegistry.Register(new TestModule(CompositionMode.Single));
            _profile.SetProviders(Category, new[] { new ProviderEntry("a"), new ProviderEntry("b") });

            PlatformServices.Build(_profile);

            CollectionAssert.AreEqual(new[] { "a" }, PlatformServices.Get<ITestService>().ActiveProviders);
        }

        [Test]
        public void Get_CategoryNotInstalled_Throws()
        {
            PlatformServices.Build(_profile);

            Assert.Throws<InvalidOperationException>(() => PlatformServices.Get<ITestService>());
        }
    }
}
