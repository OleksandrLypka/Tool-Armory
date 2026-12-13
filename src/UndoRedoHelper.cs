using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ToolArmory
{
    /// <summary>
    /// Lightweight snapshot-based Undo / Redo history controller (Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z)
    /// shared across interactive ToolArmory windows.
    /// </summary>
    public sealed class UndoRedoController
    {
        private readonly List<string> _history = new();
        private readonly int _maxStates;
        private readonly Func<string> _capture;
        private readonly Action<string> _restore;
        private int _index = -1;
        private bool _isRestoring;

        public event Action StateChanged;

        public bool CanUndo => _index > 0;
        public bool CanRedo => _index >= 0 && _index < _history.Count - 1;
        public bool IsRestoring => _isRestoring;

        public UndoRedoController(Func<string> capture, Action<string> restore, int maxStates = 60)
        {
            _capture = capture ?? throw new ArgumentNullException(nameof(capture));
            _restore = restore ?? throw new ArgumentNullException(nameof(restore));
            _maxStates = Math.Clamp(maxStates, 5, 200);
        }

        public void Record()
        {
            if (_isRestoring) return;
            string snap;
            try { snap = _capture(); }
            catch { return; }
            if (snap == null) return;

            if (_index >= 0 && _index < _history.Count && string.Equals(_history[_index], snap, StringComparison.Ordinal))
                return;

            // Drop any redo tail after current index
            if (_index + 1 < _history.Count)
                _history.RemoveRange(_index + 1, _history.Count - (_index + 1));

            _history.Add(snap);
            if (_history.Count > _maxStates)
            {
                _history.RemoveAt(0);
            }
            _index = _history.Count - 1;
            StateChanged?.Invoke();
        }

        public bool Undo()
        {
            if (!CanUndo || _isRestoring) return false;
            _isRestoring = true;
            try
            {
                _index--;
                _restore(_history[_index]);
                return true;
            }
            finally
            {
                _isRestoring = false;
                StateChanged?.Invoke();
            }
        }

        public bool Redo()
        {
            if (!CanRedo || _isRestoring) return false;
            _isRestoring = true;
            try
            {
                _index++;
                _restore(_history[_index]);
                return true;
            }
            finally
            {
                _isRestoring = false;
                StateChanged?.Invoke();
            }
        }
    }

    public static class UndoRedoManager
    {
        private static readonly ConditionalWeakTable<Window, UndoRedoController> _controllers = new();

        public static UndoRedoController Attach(Window win, Func<string> capture, Action<string> restore, int maxStates = 60)
        {
            if (win == null) throw new ArgumentNullException(nameof(win));
            var ctrl = new UndoRedoController(capture, restore, maxStates);
            _controllers.Remove(win);
            _controllers.Add(win, ctrl);

            win.PreviewKeyDown += (_, e) => HandleKeyDown(ctrl, e);
            ctrl.Record();
            return ctrl;
        }

        public static bool TryGet(Window win, out UndoRedoController controller)
        {
            controller = null;
            return win != null && _controllers.TryGetValue(win, out controller);
        }

        private static void HandleKeyDown(UndoRedoController ctrl, KeyEventArgs e)
        {
            ModifierKeys mods = Keyboard.Modifiers;
            if ((mods & ModifierKeys.Control) == 0 || (mods & ModifierKeys.Alt) != 0)
                return;

            bool isShift = (mods & ModifierKeys.Shift) != 0;
            bool isUndo = e.Key == Key.Z && !isShift;
            bool isRedo = (e.Key == Key.Y && !isShift) || (e.Key == Key.Z && isShift);
            if (!isUndo && !isRedo) return;

            // Let TextBox handle its own character-level Undo/Redo while it has text undo history;
            // fall back to window-level Undo/Redo once TextBox has nothing left to undo/redo.
            if (Keyboard.FocusedElement is TextBoxBase tb && !tb.IsReadOnly)
            {
                if (isUndo && tb.CanUndo) return;
                if (isRedo && tb.CanRedo) return;
            }

            if (isUndo && ctrl.Undo())
                e.Handled = true;
            else if (isRedo && ctrl.Redo())
                e.Handled = true;
        }
    }
}
