using Scholarr.Common.Messaging;

namespace Scholarr.Core.Messaging.Events
{
    public interface IEventAggregator
    {
        void PublishEvent<TEvent>(TEvent @event)
            where TEvent : class, IEvent;
    }
}
