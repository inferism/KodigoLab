using System;
using System.Collections;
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
                var next = value ?? string.Empty;
                if (_text == next) return;
                _text = next;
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
                var next = value ?? string.Empty;
                if (_foreColor == next) return;
                _foreColor = next;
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

    public class TextBox : Control
    {
        public string PlaceholderText { get; set; } = string.Empty;
        public event EventHandler? TextChanged;

        public override string Text
        {
            get => base.Text;
            set
            {
                var next = value ?? string.Empty;
                if (base.Text == next) return;
                base.Text = next;
                TextChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Clear() => Text = string.Empty;
    }

    public sealed class ObjectCollection : IEnumerable<object>
    {
        private readonly List<object> _items = new();
        private readonly Action? _onCleared;

        internal ObjectCollection(Action? onCleared = null)
        {
            _onCleared = onCleared;
        }

        public int Count => _items.Count;

        public object this[int index]
        {
            get => _items[index];
            set
            {
                _items[index] = value;
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public int Add(object item)
        {
            _items.Add(item ?? string.Empty);
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            return _items.Count - 1;
        }

        public void AddRange(object[] items)
        {
            if (items is null) return;
            foreach (var item in items)
            {
                _items.Add(item ?? string.Empty);
            }
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
        }

        public void Clear()
        {
            _items.Clear();
            _onCleared?.Invoke();
            KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
        }

        public void Remove(object item)
        {
            if (_items.Remove(item))
            {
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public void RemoveAt(int index)
        {
            if (index >= 0 && index < _items.Count)
            {
                _items.RemoveAt(index);
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public bool Contains(object item) => _items.Contains(item);

        public int IndexOf(object item) => _items.IndexOf(item);

        public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }

    public class ListBox : Control
    {
        private int _selectedIndex = -1;

        public ObjectCollection Items { get; }
        public event EventHandler? SelectedIndexChanged;

        public ListBox()
        {
            Items = new ObjectCollection(() => _selectedIndex = -1);
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                var clamped = (value >= 0 && value < Items.Count) ? value : -1;
                if (_selectedIndex == clamped) return;
                _selectedIndex = clamped;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public object? SelectedItem
        {
            get => (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex] : null;
            set => SelectedIndex = value is null ? -1 : Items.IndexOf(value);
        }
    }

    public class ComboBox : Control
    {
        private int _selectedIndex = -1;

        public ObjectCollection Items { get; }
        public event EventHandler? SelectedIndexChanged;

        public ComboBox()
        {
            Items = new ObjectCollection(() => _selectedIndex = -1);
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                var clamped = (value >= 0 && value < Items.Count) ? value : -1;
                if (_selectedIndex == clamped) return;
                _selectedIndex = clamped;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                KodigoLab.VbEngine.WinFormsRuntimeContext.Current?.NotifyChanged();
            }
        }

        public object? SelectedItem
        {
            get => (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex] : null;
            set => SelectedIndex = value is null ? -1 : Items.IndexOf(value);
        }

        public override string Text
        {
            get => SelectedItem?.ToString() ?? base.Text;
            set
            {
                var target = value ?? string.Empty;
                for (var i = 0; i < Items.Count; i++)
                {
                    if (string.Equals(Items[i]?.ToString(), target, StringComparison.OrdinalIgnoreCase))
                    {
                        SelectedIndex = i;
                        return;
                    }
                }
                _selectedIndex = -1;
                base.Text = target;
            }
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
