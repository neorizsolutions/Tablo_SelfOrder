using System;
using System.Collections.Generic;
using System.Linq;
using Tablo.Application.Payments;

namespace Tablo.Infrastructure.Services.Payments
{
    public class PaymentProviderFactory : IPaymentProviderFactory
    {
        private readonly IEnumerable<IPaymentProvider> _providers;

        public PaymentProviderFactory(IEnumerable<IPaymentProvider> providers)
        {
            _providers = providers;
        }

        public IPaymentProvider GetProvider(string gatewayName)
        {
            var provider = _providers.FirstOrDefault(p => p.GatewayName.Equals(gatewayName, StringComparison.OrdinalIgnoreCase));
            if (provider == null)
            {
                throw new NotSupportedException($"Payment provider '{gatewayName}' is not supported.");
            }
            return provider;
        }
    }
}
