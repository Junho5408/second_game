using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Events
{
    /// <summary>거부 (로그용)</summary>
    public sealed class CommandRejectedEvent : GameEvent
    {
        public CommandRejectedEvent(GameTime time, Command command, RejectReason reason)
            : base(time)
        {
            Command = command;
            Reason = reason;
        }

        public override EventKind Kind => EventKind.CommandRejected;

        public Command Command { get; }

        public RejectReason Reason { get; }
    }

    /// <summary>Travel/Rest 멈춤</summary>
    public sealed class AutoStoppedEvent : GameEvent
    {
        public AutoStoppedEvent(GameTime time, AutoStopReason reason)
            : base(time)
        {
            Reason = reason;
        }

        public override EventKind Kind => EventKind.AutoStopped;

        public AutoStopReason Reason { get; }
    }

    /// <summary>호스트 관찰자(P11)가 덧붙임</summary>
    public sealed class GuideTriggeredEvent : GameEvent
    {
        public GuideTriggeredEvent(GameTime time, string guideId)
            : base(time)
        {
            GuideId = guideId;
        }

        public override EventKind Kind => EventKind.GuideTriggered;

        public string GuideId { get; }
    }

    /// <summary>LogWriter가 단계 끝에 덧붙임</summary>
    public sealed class LogLineEvent : GameEvent
    {
        public LogLineEvent(GameTime time, string text, LogCategory category)
            : base(time)
        {
            Text = text;
            Category = category;
        }

        public override EventKind Kind => EventKind.LogLine;

        public string Text { get; }

        public LogCategory Category { get; }
    }
}
