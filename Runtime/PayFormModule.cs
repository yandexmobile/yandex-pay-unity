using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Scripting;

namespace Yandex.Pay.Form
{
    public sealed class PayFormModule : YPayModule<IPayForm>
    {
        private const string BridgeClass = "com.yandex.pay.unity.payform.PayFormBridge";
        private const string CreateFlowMethod = "createFlow";
        private readonly string merchantId;

        public PayFormModule(string merchantId) : base(() => new PayFormApi())
        {
            if (string.IsNullOrWhiteSpace(merchantId))
                throw new ArgumentException("A merchant ID is required.", nameof(merchantId));
            this.merchantId = merchantId;
        }

        protected internal override AndroidJavaObject CreateAndroidFlow()
        {
            using var bridge = new AndroidJavaClass(BridgeClass);
            return bridge.CallStatic<AndroidJavaObject>(CreateFlowMethod, merchantId);
        }

        private sealed class PayFormApi : IPayForm
        {
            private const string PurchaseMethod = "purchase";
            private const string RecoverMethod = "getUnhandledPaymentSuccesses";
            private const string ConfirmMethod = "confirmDelivery";

            private void EnsureCurrentModule()
            {
                if (!ReferenceEquals(this, YPay.PayForm))
                    throw new InvalidOperationException("The pay-form module was reinitialized.");
            }

            public void Purchase(string paymentUrl, Action<PayFormResult> onResult)
            {
                if (onResult == null) throw new ArgumentNullException(nameof(onResult));
                var listener = new PurchaseListener(onResult);
                try
                {
                    EnsureCurrentModule();
                    if (string.IsNullOrWhiteSpace(paymentUrl))
                        throw new ArgumentException("A payment URL is required.", nameof(paymentUrl));
                    using var bridge = new AndroidJavaClass(BridgeClass);
                    bridge.CallStatic(PurchaseMethod, paymentUrl, listener);
                }
                catch (Exception error) { listener.onFailure(error.Message); }
            }

            public void GetUnhandledPaymentSuccesses(Action<PayFormRecoveryResult> onResult)
            {
                var listener = new RecoveryListener(onResult);
                try
                {
                    EnsureCurrentModule();
                    using var bridge = new AndroidJavaClass(BridgeClass);
                    bridge.CallStatic(RecoverMethod, listener);
                }
                catch (Exception error) { listener.onFailure(error.Message); }
            }

            public void ConfirmDelivery(string orderId, Action<PayFormOperationResult> onResult)
            {
                var listener = new DeliveryListener(onResult);
                try
                {
                    EnsureCurrentModule();
                    if (string.IsNullOrWhiteSpace(orderId))
                        throw new ArgumentException("An order ID is required.", nameof(orderId));
                    using var bridge = new AndroidJavaClass(BridgeClass);
                    bridge.CallStatic(ConfirmMethod, orderId, listener);
                }
                catch (Exception error) { listener.onFailure(error.Message); }
            }
        }

        private abstract class ResultListener<T> : AndroidJavaProxy
        {
            private readonly SynchronizationContext unityContext;
            private Action<T> callback;

            protected ResultListener(string listenerClass, Action<T> onResult) : base(listenerClass)
            {
                callback = onResult ?? throw new ArgumentNullException(nameof(onResult));
                unityContext = SynchronizationContext.Current ??
                    throw new InvalidOperationException("Call the pay-form API on the Unity main thread.");
            }

            protected void Deliver(T result)
            {
                var completed = Interlocked.Exchange(ref callback, null);
                if (completed != null) unityContext.Post(_ => completed(result), null);
            }
        }

        private sealed class PurchaseListener : ResultListener<PayFormResult>
        {
            private const string ListenerClass = BridgeClass + "$Listener";
            internal PurchaseListener(Action<PayFormResult> callback) : base(ListenerClass, callback) { }
            [Preserve] public void onSuccess(string orderId) => Deliver(new PayFormResult.Success(orderId));
            [Preserve] public void onFailure(string message) => Deliver(new PayFormResult.Failure(message));
            [Preserve] public void onCancelled() => Deliver(new PayFormResult.Cancelled());
        }

        private sealed class RecoveryListener : ResultListener<PayFormRecoveryResult>
        {
            private const string ListenerClass = BridgeClass + "$RecoveryListener";
            internal RecoveryListener(Action<PayFormRecoveryResult> callback) : base(ListenerClass, callback) { }
            [Preserve] public void onSuccess(string[] orderIds) => Deliver(new PayFormRecoveryResult(orderIds, null));
            [Preserve] public void onFailure(string message) => Deliver(new PayFormRecoveryResult(null, message));
        }

        private sealed class DeliveryListener : ResultListener<PayFormOperationResult>
        {
            private const string ListenerClass = BridgeClass + "$DeliveryListener";
            internal DeliveryListener(Action<PayFormOperationResult> callback) : base(ListenerClass, callback) { }
            [Preserve] public void onSuccess() => Deliver(new PayFormOperationResult(null));
            [Preserve] public void onFailure(string message) => Deliver(new PayFormOperationResult(message));
        }
    }
}
