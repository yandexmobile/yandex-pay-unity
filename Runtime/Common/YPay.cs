using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Yandex.Pay
{
    public static partial class YPay
    {
        private static readonly SemaphoreSlim Lifecycle = new SemaphoreSlim(1, 1);
        private static volatile Dictionary<Type, object> registered;

        public static void Init(
            YPayEnvironment environment,
            YPayModule[] modules,
            YPayLocale locale = YPayLocale.System,
            YPayTheme theme = YPayTheme.System)
        {
            Init(new YPayConfig(environment, locale, theme), modules);
        }

        public static void Init(YPayConfig config, YPayModule[] modules)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            if (!Lifecycle.Wait(0))
                throw new InvalidOperationException("Another YPay.Init or YPay.Clear call is still in progress.");
            try
            {
                if (registered != null) return;
                var selected = (YPayModule[])modules.Clone();
                var apis = new Dictionary<Type, object>();
                foreach (var module in selected)
                {
                    if (module == null) throw new ArgumentException("A module cannot be null.", nameof(modules));
                    if (!apis.TryAdd(module.ApiType, module.CreateApi()))
                        throw new ArgumentException($"Duplicate module for {module.ApiType.Name}.", nameof(modules));
                }
                AndroidSdkBridge.Init(config, selected);
                registered = apis;
            }
            finally { Lifecycle.Release(); }
        }

        public static async Task Clear()
        {
            await Lifecycle.WaitAsync();
            try
            {
                if (registered == null) return;
                await AndroidSdkBridge.ClearAsync(() => registered = null);
            }
            finally { Lifecycle.Release(); }
        }

        internal static TApi GetModule<TApi>(string moduleName) where TApi : class
        {
            var apis = registered;
            if (apis != null && apis.TryGetValue(typeof(TApi), out var api)) return (TApi)api;
            throw new InvalidOperationException($"Call YPay.Init with {moduleName} before accessing this module.");
        }
    }
}
