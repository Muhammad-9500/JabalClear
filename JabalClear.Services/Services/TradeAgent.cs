using JabalClear.Services.Services.Interfaces;

namespace JabalClear.Services.Services;

public class TradeAgent : ITradeAgent
{
    public virtual string Name => GetType().Name;
}
