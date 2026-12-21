using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Yandex.Pay.Form")]

namespace Yandex.Pay
{
    public interface IPayForm
    {
        /// <summary>Opens the Android payment form and delivers its result on the Unity main thread.</summary>
        void Purchase(string paymentUrl, Action<PayFormResult> onResult);

        /// <summary>Returns paid orders awaiting delivery for the current merchant and environment.</summary>
        void GetUnhandledPaymentSuccesses(Action<PayFormRecoveryResult> onResult);

        /// <summary>Confirms that the game delivered the order. Repeating a confirmation is safe.</summary>
        void ConfirmDelivery(string orderId, Action<PayFormOperationResult> onResult);
    }

    public class PayFormOperationResult
    {
        public bool IsSuccess => ErrorMessage == null;
        public string ErrorMessage { get; }
        internal PayFormOperationResult(string errorMessage) => ErrorMessage = errorMessage;
    }

    public sealed class PayFormRecoveryResult : PayFormOperationResult
    {
        /// <summary>Order IDs on success, or null if recovery failed.</summary>
        public IReadOnlyList<string> OrderIds { get; }
        internal PayFormRecoveryResult(string[] orderIds, string errorMessage) : base(errorMessage) => OrderIds = orderIds;
    }

    public abstract class PayFormResult
    {
        private PayFormResult() { }

        public sealed class Success : PayFormResult
        {
            public string OrderId { get; }
            internal Success(string orderId) => OrderId = orderId;
        }

        public sealed class Failure : PayFormResult
        {
            public string ErrorMessage { get; }
            internal Failure(string errorMessage) => ErrorMessage = errorMessage;
        }

        public sealed class Cancelled : PayFormResult { }
    }

    public static partial class YPay
    {
        public static IPayForm PayForm => GetModule<IPayForm>("PayFormModule");
    }
}
