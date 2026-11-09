using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoModeASUS
{
    /// <summary>
    /// Ctrl+G 候选浮层：无边框、置顶、自绘列表，不占任务栏、不进 Alt+Tab。
    /// 键盘契约：↑↓ 移动选择；Enter 注入并交还焦点；Esc 只关闭浮层，文件对话框保持打开。
    /// </summary>
    internal sealed class QuickJumpPanel : Form
    {
        private const int ITEM_HEIGHT = 30;
        private const int MAX_VISIBLE = 8;
        private const int PADDING = 1;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private readonly IntPtr _dialog;
        private readonly List<QuickJump.JumpCandidate> _items;
        private readonly ListBox _list;
        private bool _closing;
        private bool _wasActive;

        internal IntPtr Dialog { get { return _dialog; } }

        internal QuickJumpPanel(IntPtr dialog, List<QuickJump.JumpCandidate> candidates)
        {
            _dialog = dialog;
            _items = OrderCandidates(candidates);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            MinimizeBox = false;
            MaximizeBox = false;
            KeyPreview = true;
            BackColor = Color.FromArgb(196, 196, 196); // 1px 边框
            Padding = new Padding(PADDING);

            _list = new ListBox();
            _list.BorderStyle = BorderStyle.None;
            _list.DrawMode = DrawMode.OwnerDrawFixed;
            _list.ItemHeight = ITEM_HEIGHT;
            _list.IntegralHeight = false;
            _list.HorizontalScrollbar = false;
            _list.SelectionMode = SelectionMode.One;
            _list.BackColor = Color.White;
            _list.Dock = DockStyle.Fill;
            _list.DrawItem += DrawItem;
            _list.DoubleClick += delegate { AcceptSelection(); };
            Controls.Add(_list);

            int visible = Math.Max(1, Math.Min(_items.Count, MAX_VISIBLE));
            ClientSize = new Size(520, visible * ITEM_HEIGHT + PADDING * 2);
            foreach (var c in _items) _list.Items.Add(BuildText(c));
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;

            Activated += delegate { _wasActive = true; };
            Deactivate += delegate { if (_wasActive) ClosePanel(false); };
            KeyDown += OnPanelKeyDown;
        }

        /// <summary>ProcessCmdKey 之外的兜底键盘处理（含早期拦截，避免方向键被列表吞掉）。</summary>
        private void OnPanelKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Escape:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    ClosePanel(true);
                    break;
                case Keys.Enter:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    AcceptSelection();
                    break;
                case Keys.Up:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    MoveSelection(-1);
                    break;
                case Keys.Down:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    MoveSelection(1);
                    break;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        /// <summary>显示在"文件名"编辑框下方（空间不足时改到上方），并限制在屏幕工作区。</summary>
        internal void ShowNear(Rectangle anchor)
        {
            Rectangle wa = anchor.IsEmpty
                ? Screen.PrimaryScreen.WorkingArea
                : Screen.FromRectangle(anchor).WorkingArea;

            int width = anchor.IsEmpty ? 520 : Math.Max(440, Math.Min(anchor.Width + 240, 760));
            if (width > wa.Width) width = wa.Width;

            int height = ClientSize.Height;
            int x = anchor.IsEmpty ? wa.Left + (wa.Width - width) / 2 : anchor.Left;
            int y = anchor.IsEmpty ? wa.Top + (wa.Height - height) / 2 : anchor.Bottom + 6;
            if (y + height > wa.Bottom)
                y = anchor.IsEmpty ? wa.Bottom - height : anchor.Top - height - 6;
            if (y < wa.Top) y = wa.Top;
            if (x + width > wa.Right) x = wa.Right - width;
            if (x < wa.Left) x = wa.Left;

            SetBounds(x, y, width, height);
            Show();
            Activate();
            SetForegroundWindow(Handle);
            _list.Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Escape:
                    ClosePanel(true);
                    return true;
                case Keys.Enter:
                    AcceptSelection();
                    return true;
                case Keys.Up:
                    MoveSelection(-1);
                    return true;
                case Keys.Down:
                    MoveSelection(1);
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>确认当前项：先隐藏浮层，再注入路径（注入内部会把前台还给对话框）。</summary>
        private void AcceptSelection()
        {
            if (_closing || _dialog == IntPtr.Zero) return;
            int i = _list.SelectedIndex;
            if (i < 0 || i >= _items.Count) return;

            _closing = true;
            Hide();
            QuickJump.InjectCandidate(_dialog, _items[i].Path);
            DeferredClose();
        }

        /// <summary>关闭浮层；restoreFocus=true 时把焦点交还对话框（Esc/取消）。</summary>
        private void ClosePanel(bool restoreFocus)
        {
            if (_closing) return;
            _closing = true;
            Hide();
            if (restoreFocus) QuickJump.RestoreDialogFocus(_dialog);
            DeferredClose();
        }

        private void DeferredClose()
        {
            try
            {
                BeginInvoke(new Action(delegate { try { Close(); } catch { } }));
            }
            catch
            {
                try { Close(); } catch { }
            }
        }

        /// <summary>供 QuickJump 重建/卸载时强制关闭（绕过“取消关闭需交还焦点”的保护）。</summary>
        internal void CloseImmediately()
        {
            _closing = true;
            try { Hide(); Close(); } catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_closing)
            {
                // 外部关闭（Alt+F4 等）也按"取消"处理，保证对话框仍获得焦点
                e.Cancel = true;
                ClosePanel(true);
                return;
            }
            base.OnFormClosing(e);
            QuickJump.NotifyPanelClosed(this);
        }

        private void MoveSelection(int delta)
        {
            if (_items.Count == 0) return;
            int i = _list.SelectedIndex;
            i = i < 0 ? 0 : i + delta;
            if (i < 0) i = 0;
            if (i >= _items.Count) i = _items.Count - 1;
            _list.SelectedIndex = i;
        }

        private void DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _items.Count) return;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color back = selected ? Color.FromArgb(0, 120, 215) : Color.White;
            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            TextRenderer.DrawText(e.Graphics, _list.Items[e.Index].ToString(), _list.Font,
                new Rectangle(e.Bounds.Left + 10, e.Bounds.Top, e.Bounds.Width - 20, e.Bounds.Height),
                selected ? Color.White : Color.FromArgb(32, 32, 32),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (!selected && e.Index < _list.Items.Count - 1)
            {
                using (var pen = new Pen(Color.FromArgb(236, 236, 236)))
                    e.Graphics.DrawLine(pen, e.Bounds.Left + 10, e.Bounds.Bottom - 1,
                        e.Bounds.Right - 10, e.Bounds.Bottom - 1);
            }
        }

        /// <summary>排序：最近帧的活动标签优先，其次最近帧其他标签，再次其他帧的活动标签，最后其余窗口。</summary>
        private static List<QuickJump.JumpCandidate> OrderCandidates(List<QuickJump.JumpCandidate> src)
        {
            var dst = new List<QuickJump.JumpCandidate>(src.Count);
            Collect(dst, src, true, true);
            Collect(dst, src, true, false);
            Collect(dst, src, false, true);
            Collect(dst, src, false, false);
            return dst;
        }

        private static void Collect(List<QuickJump.JumpCandidate> dst, List<QuickJump.JumpCandidate> src,
            bool mostRecent, bool active)
        {
            foreach (var c in src)
            {
                if (c.IsMostRecentFrame != mostRecent) continue;
                if (c.IsActiveTab != active) continue;
                dst.Add(c);
            }
        }

        private static string BuildText(QuickJump.JumpCandidate c)
        {
            string tag;
            if (c.IsMostRecentFrame && c.IsActiveTab) tag = "[当前] ";
            else if (c.IsMostRecentFrame) tag = "[最近] ";
            else if (c.IsActiveTab) tag = "[标签] ";
            else tag = "[窗口] ";
            return tag + c.Path;
        }
    }
}
