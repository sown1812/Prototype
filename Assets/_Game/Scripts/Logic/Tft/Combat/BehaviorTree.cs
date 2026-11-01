using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Logic.Tft
{
    /// <summary>Kết quả một lần chạy nút cây hành vi.</summary>
    public enum BtStatus
    {
        /// <summary>Nút không làm được việc của nó – cha thử nhánh khác.</summary>
        Failure,
        /// <summary>Nút đã chọn xong hành động (hoặc điều kiện đúng).</summary>
        Success,
        /// <summary>Nút còn đang làm, giữ nguyên cho tick sau. Cây L1 chạy lại từ gốc mỗi lần
        /// quyết định nên hiện chưa nút nào trả về giá trị này; giữ để các cây sau dùng được.</summary>
        Running,
    }

    /// <summary>
    /// Dữ liệu một lần quyết định, dùng chung cho mọi nút trong cây. Nút điều kiện đọc trạng thái
    /// trận và ghi lại thứ nó tra được (<see cref="Forced"/>, <see cref="Target"/>, <see cref="Nearest"/>)
    /// để nút hành động phía sau không phải tra lại.
    /// Một đối tượng được dùng lại qua các quyết định để không cấp phát mỗi tick; brain chỉ chạy
    /// tuần tự trong một trận nên không cần đồng bộ (giống các bộ nhớ khác của brain).
    /// </summary>
    public sealed class BtContext
    {
        public CombatUnit Self { get; private set; }
        public ICombatState State { get; private set; }
        public UtilityWeights Weights { get; private set; }

        /// <summary>Hành động nút lá đã chọn; mặc định là đứng yên.</summary>
        public UnitAction Action { get; set; }
        /// <summary>Kẻ đang khiêu khích <see cref="Self"/>, do nút điều kiện tra ra.</summary>
        public CombatUnit Forced { get; set; }
        /// <summary>Mục tiêu Utility AI đã chấm điểm cao nhất.</summary>
        public CombatUnit Target { get; set; }
        /// <summary>Địch gần nhất đang trong tầm – dùng cho nhánh dự phòng khi bị chặn đường.</summary>
        public CombatUnit Nearest { get; set; }
        /// <summary>Mục tiêu đang áp sát đồng minh cần che chắn (ảnh hưởng chế độ báo cho View).</summary>
        public bool Protecting { get; set; }

        /// <summary>Đặt lại cho một lần quyết định mới.</summary>
        public void Begin(CombatUnit self, ICombatState state, UtilityWeights weights)
        {
            Self = self;
            State = state;
            Weights = weights;
            Action = UnitAction.Hold;
            Forced = null;
            Target = null;
            Nearest = null;
            Protecting = false;
        }
    }

    /// <summary>
    /// Nút cây hành vi. Tập nút: <see cref="BtSelector"/>, <see cref="BtSequence"/> (nút ghép),
    /// <see cref="BtInverter"/>, <see cref="BtGuard"/> (nút trang trí), <see cref="BtCondition"/>,
    /// <see cref="BtAction"/> (nút lá). Cây không giữ trạng thái giữa các tick nên chạy lại từ gốc
    /// mỗi lần quyết định vẫn tất định.
    /// </summary>
    public abstract class BtNode
    {
        internal static readonly BtNode[] NoChildren = new BtNode[0];

        public string Name { get; }

        protected BtNode(string name)
        {
            Name = string.IsNullOrEmpty(name) ? GetType().Name : name;
        }

        public abstract BtStatus Tick(BtContext context);

        public virtual IReadOnlyList<BtNode> Children => NoChildren;

        /// <summary>Loại nút để in cây (Selector, Sequence, Condition...).</summary>
        public virtual string Kind => GetType().Name.StartsWith("Bt") ? GetType().Name.Substring(2) : GetType().Name;

        /// <summary>Vẽ cây thành văn bản thụt lề – dùng cho báo cáo và lớp phủ debug.</summary>
        public string Describe()
        {
            var sb = new StringBuilder();
            Describe(sb, 0);
            return sb.ToString();
        }

        private void Describe(StringBuilder sb, int depth)
        {
            sb.Append(' ', depth * 2).Append(Kind).Append(": ").Append(Name).Append('\n');
            var children = Children;
            for (int i = 0; i < children.Count; i++) children[i]?.Describe(sb, depth + 1);
        }

        /// <summary>Tổng số nút của cây con (tính cả chính nó).</summary>
        public int CountNodes()
        {
            int n = 1;
            var children = Children;
            for (int i = 0; i < children.Count; i++) if (children[i] != null) n += children[i].CountNodes();
            return n;
        }
    }

    /// <summary>Nút ghép – giữ danh sách con theo thứ tự cố định.</summary>
    public abstract class BtComposite : BtNode
    {
        private readonly BtNode[] _children;

        protected BtComposite(string name, params BtNode[] children) : base(name)
        {
            _children = children ?? NoChildren;
        }

        public override IReadOnlyList<BtNode> Children => _children;
        protected BtNode[] Items => _children;
    }

    /// <summary>Chạy con theo thứ tự, dừng ở con đầu tiên **không** thất bại. Hết con mà vẫn thất bại thì thất bại.</summary>
    public sealed class BtSelector : BtComposite
    {
        public BtSelector(string name, params BtNode[] children) : base(name, children) { }

        public override BtStatus Tick(BtContext context)
        {
            var items = Items;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var status = items[i].Tick(context);
                if (status != BtStatus.Failure) return status;
            }
            return BtStatus.Failure;
        }
    }

    /// <summary>Chạy con theo thứ tự, dừng ở con đầu tiên **không** thành công. Hết con thì thành công.</summary>
    public sealed class BtSequence : BtComposite
    {
        public BtSequence(string name, params BtNode[] children) : base(name, children) { }

        public override BtStatus Tick(BtContext context)
        {
            var items = Items;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var status = items[i].Tick(context);
                if (status != BtStatus.Success) return status;
            }
            return BtStatus.Success;
        }
    }

    /// <summary>Nút trang trí – bọc đúng một con.</summary>
    public abstract class BtDecorator : BtNode
    {
        private readonly BtNode[] _children;

        protected BtDecorator(string name, BtNode child) : base(name)
        {
            _children = child == null ? NoChildren : new[] { child };
        }

        public BtNode Child => _children.Length > 0 ? _children[0] : null;
        public override IReadOnlyList<BtNode> Children => _children;
    }

    /// <summary>Đảo Success ↔ Failure; Running giữ nguyên.</summary>
    public sealed class BtInverter : BtDecorator
    {
        public BtInverter(string name, BtNode child) : base(name, child) { }

        public override BtStatus Tick(BtContext context)
        {
            if (Child == null) return BtStatus.Failure;
            var status = Child.Tick(context);
            if (status == BtStatus.Success) return BtStatus.Failure;
            if (status == BtStatus.Failure) return BtStatus.Success;
            return status;
        }
    }

    /// <summary>Chỉ cho con chạy khi điều kiện đúng; điều kiện sai thì thất bại ngay.</summary>
    public sealed class BtGuard : BtDecorator
    {
        private readonly Func<BtContext, bool> _condition;

        public BtGuard(string name, Func<BtContext, bool> condition, BtNode child) : base(name, child)
        {
            _condition = condition;
        }

        public override BtStatus Tick(BtContext context)
        {
            if (_condition == null || Child == null || !_condition(context)) return BtStatus.Failure;
            return Child.Tick(context);
        }
    }

    /// <summary>Nút lá kiểm tra tình huống – không sinh hành động.</summary>
    public sealed class BtCondition : BtNode
    {
        private readonly Func<BtContext, bool> _test;

        public BtCondition(string name, Func<BtContext, bool> test) : base(name)
        {
            _test = test;
        }

        public override BtStatus Tick(BtContext context) =>
            _test != null && _test(context) ? BtStatus.Success : BtStatus.Failure;
    }

    /// <summary>Nút lá sinh hành động: ghi vào <see cref="BtContext.Action"/> rồi trả Success, hoặc Failure nếu không làm được.</summary>
    public sealed class BtAction : BtNode
    {
        private readonly Func<BtContext, BtStatus> _run;

        public BtAction(string name, Func<BtContext, BtStatus> run) : base(name)
        {
            _run = run;
        }

        public override BtStatus Tick(BtContext context) =>
            _run == null ? BtStatus.Failure : _run(context);
    }
}
