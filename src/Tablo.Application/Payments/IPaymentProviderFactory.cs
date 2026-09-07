using System;

namespace Tablo.Application.Payments
{
    public interface IPaymentProviderFactory
    {
        IPaymentProvider GetProvider(string gatewayName);
    }
}
