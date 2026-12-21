using System;
using UnityEngine;

namespace Yandex.Pay
{
    public abstract class YPayModule
    {
        internal Type ApiType { get; }
        internal Func<object> CreateApi { get; }

        internal YPayModule(Type apiType, Func<object> createApi)
        {
            ApiType = apiType;
            CreateApi = createApi ?? throw new ArgumentNullException(nameof(createApi));
        }

        protected internal abstract AndroidJavaObject CreateAndroidFlow();
    }

    public abstract class YPayModule<TApi> : YPayModule where TApi : class
    {
        protected YPayModule(TApi api) : this(() => api)
        {
            if (api == null) throw new ArgumentNullException(nameof(api));
        }

        internal YPayModule(Func<TApi> createApi) : base(typeof(TApi), createApi) { }
    }
}
