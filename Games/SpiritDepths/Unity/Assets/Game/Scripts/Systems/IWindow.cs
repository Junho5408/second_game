namespace SpiritDepths.Runtime.Systems
{
    /// <summary>A window or modal (IC-18). <see cref="WindowHost.Register"/> also registers it as a UI layer.</summary>
    public interface IWindow : IUiLayer
    {
        WindowId Id { get; }

        bool IsOpen { get; }

        void Open(object arg);

        void Close();

        /// <summary>True when the window consumed the input.</summary>
        bool HandleInput(InputFrame f);

        /// <summary>An open modal takes every input (nothing reaches the board).</summary>
        bool IsModal { get; }
    }
}
