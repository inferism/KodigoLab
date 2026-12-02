using System;
using System.Collections.Generic;
using System.Threading;

namespace KodigoLab.VbEngine
{
    public sealed record MessageBoxEntry(string Text, string Caption);

    public sealed class WinFormsRuntimeContext
    {
        private static readonly AsyncLocal<WinFormsRuntimeContext?> CurrentContext = new();

        public static WinFormsRuntimeContext? Current => CurrentContext.Value;

        public Queue<MessageBoxEntry> PendingMessages { get; } = new();
        public List<MessageBoxEntry> CapturedMessages { get; } = new();
        public Action? OnStateChanged { get; set; }

        public IDisposable Enter()
        {
            var previous = CurrentContext.Value;
            CurrentContext.Value = this;
            return new Scope(previous);
        }

        public void EnqueueMessage(string text, string caption)
        {
            var entry = new MessageBoxEntry(text, caption);
            PendingMessages.Enqueue(entry);
            CapturedMessages.Add(entry);
            OnStateChanged?.Invoke();
        }

        public void NotifyChanged() => OnStateChanged?.Invoke();

        private sealed class Scope(WinFormsRuntimeContext? previous) : IDisposable
        {
            public void Dispose() => CurrentContext.Value = previous;
        }
    }
}

namespace System.Windows.Forms
{
    public enum DialogResult
    {
        None = 0,
        OK = 1,
        Cancel = 2,
        Yes = 6,
        No = 7
    }

    public enum MessageBoxButtons
    {
        OK = 0,
        OKCancel = 1,
        YesNo = 4
    }

    public enum MessageBoxIcon
    {
        None = 0,
        Error = 16,
        Question = 32,
        Warning = 48,
        Information = 64
    }

    public class Control
    {
        private string _text = string.Empty;
        private bool _visible = true;
        private bool _enabled = true;
        private string _foreColor = string.Empty;

        public string Name { get; set; } = string.Empty;

        public virtual string Text
        {
            get => _text;
            set
            {
                if (_text == value) return;
                _text = value ?? string.Empty;
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public bool Visible
        {
            get => _visible;
            set
            {
                if (_visible == value) return;
                _visible = value;
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public string ForeColor
        {
            get => _foreColor;
            set
            {
                if (_foreColor == value) return;
                _foreColor = value ?? string.Empty;
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }
    }

    public class Label : Control { }

    public class Button : Control
    {
        public event EventHandler? Click;

        public void PerformClick()
        {
            if (!Enabled) return;
            Click?.Invoke(this, EventArgs.Empty);
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
        }
    }

    public class Form : Control
    {
        public List<Control> Controls { get; } = new();
        public event EventHandler? Load;

        public void RaiseLoad()
        {
            Load?.Invoke(this, EventArgs.Empty);
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
        }
    }

    // shortcut: WASM runs single-threaded on the browser UI thread, so MessageBox.Show queues dialogs and returns DialogResult.OK immediately; upgrade to WebWorker/async only if Yes/No branching is needed.
    public static class MessageBox
    {
        public static DialogResult Show(string text) => Show(text, "MessageBox");

        public static DialogResult Show(string text, string caption)
        {
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.EnqueueMessage(
                text ?? string.Empty,
                string.IsNullOrWhiteSpace(caption) ? "MessageBox" : caption);
            return DialogResult.OK;
        }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons) =>
            Show(text, caption);

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) =>
            Show(text, caption);
    }
}
