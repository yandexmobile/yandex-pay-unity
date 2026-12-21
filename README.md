# Yandex Pay для Unity

Платёжная форма Yandex Pay позволяет принять оплату в Android-сборке игры по ссылке заказа.

## Подключите платёжную форму

1. Установите в Unity Hub компонент **Android Build Support** с SDK, NDK и OpenJDK. В проекте выберите платформу Android.
2. Установите Git, настройте доступ к репозиторию плагина и добавьте зависимость в `Packages/manifest.json`.

   ```json
   {
     "dependencies": {
       "com.yandex.pay.form": "https://github.com/yandexmobile/yandex-pay-unity.git#v3.14.3"
     }
   }
   ```

3. Откройте проект в Unity и дождитесь установки **Yandex Pay Form**.
4. [Зарегистрируйте Android-приложение](https://pay.yandex.ru/docs/ru/custom/mobile-sdk/yandex-pay-kit/android/general-guides/installation) с его Application ID и отпечатком сертификата подписи.
5. В **Edit → Project Settings → Yandex Pay** укажите **Client ID** и **Pay Client ID**.

## Инициализируйте Yandex Pay

Добавьте `using Yandex.Pay;` и `using Yandex.Pay.Form;`.[^asmdef] Вызовите `YPay.Init` из главного потока Unity.

```csharp
YPay.Init(
    environment: YPayEnvironment.Sandbox,
    modules: new YPayModule[] { new PayFormModule(merchantId) });
```

Язык и тему формы можно задать параметрами `locale` и `theme`. Перед сменой магазина или набора модулей выполните `await YPay.Clear()`.

## Откройте форму и обработайте результат

`YPay.PayForm.Purchase(paymentUrl, onResult)` открывает форму по платёжной ссылке заказа. Колбэк `onResult` получает результат на главном потоке Unity.

| Результат | Значение |
|---|---|
| `PayFormResult.Success` | Заказ оплачен. Идентификатор заказа доступен в `OrderId`. |
| `PayFormResult.Failure` | Ошибка оплаты. Описание доступно в `ErrorMessage`. |
| `PayFormResult.Cancelled` | Форма закрыта. |

## Восстановите покупки и подтвердите выдачу

После инициализации вызовите `YPay.PayForm.GetUnhandledPaymentSuccesses(onResult)`. При успешном запросе `OrderIds` содержит идентификаторы оплаченных заказов, по которым выдача ещё не подтверждена.

Выдавайте товар один раз для каждого `OrderId`. После выдачи вызовите `YPay.PayForm.ConfirmDelivery(orderId, onResult)`.

В обоих случаях колбэк получает объект со свойствами `IsSuccess` и `ErrorMessage`.

[^asmdef]: Если вы используете собственные `.asmdef`, добавьте `Yandex.Pay.Common` и `Yandex.Pay.Form` в **Assembly Definition References** модуля, который вызывает SDK.
