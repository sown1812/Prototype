using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    /// <summary>
    /// Tập nút cây hành vi (Selector / Sequence / Inverter / Guard / Condition / Action) và cây của 4 vai trò
    /// mà <see cref="UtilityBrain"/> dựng. Hành vi end-to-end của L1 do <c>UtilityBrainTests</c> kiểm.
    /// </summary>
    public class BehaviorTreeTests
    {
        private static BtContext Ctx()
        {
            var c = new BtContext();
            c.Begin(null, null, null); // các nút trong test không đọc trạng thái trận
            return c;
        }

        private static BtNode Leaf(string name, BtStatus status) =>
            new BtAction(name, _ => status);

        /// <summary>Nút lá ghi lại thứ tự được chạy, để kiểm nút ghép có dừng đúng chỗ.</summary>
        private static BtNode Recording(string name, BtStatus status, List<string> log) =>
            new BtAction(name, _ => { log.Add(name); return status; });

        // ---------------- Nút ghép ----------------

        [Test]
        public void Selector_RunsChildrenUntilOneDoesNotFail()
        {
            var log = new List<string>();
            var node = new BtSelector("sel",
                Recording("a", BtStatus.Failure, log),
                Recording("b", BtStatus.Success, log),
                Recording("c", BtStatus.Success, log));

            Assert.AreEqual(BtStatus.Success, node.Tick(Ctx()));
            CollectionAssert.AreEqual(new[] { "a", "b" }, log, "phải dừng ở con đầu tiên không thất bại");
        }

        [Test]
        public void Selector_FailsWhenEveryChildFails()
        {
            var node = new BtSelector("sel", Leaf("a", BtStatus.Failure), Leaf("b", BtStatus.Failure));
            Assert.AreEqual(BtStatus.Failure, node.Tick(Ctx()));
        }

        [Test]
        public void Selector_PassesRunningThrough()
        {
            var node = new BtSelector("sel", Leaf("a", BtStatus.Failure), Leaf("b", BtStatus.Running));
            Assert.AreEqual(BtStatus.Running, node.Tick(Ctx()));
        }

        [Test]
        public void Sequence_RunsChildrenUntilOneDoesNotSucceed()
        {
            var log = new List<string>();
            var node = new BtSequence("seq",
                Recording("a", BtStatus.Success, log),
                Recording("b", BtStatus.Failure, log),
                Recording("c", BtStatus.Success, log));

            Assert.AreEqual(BtStatus.Failure, node.Tick(Ctx()));
            CollectionAssert.AreEqual(new[] { "a", "b" }, log, "phải dừng ở con đầu tiên không thành công");
        }

        [Test]
        public void Sequence_SucceedsWhenEveryChildSucceeds()
        {
            var log = new List<string>();
            var node = new BtSequence("seq",
                Recording("a", BtStatus.Success, log),
                Recording("b", BtStatus.Success, log));

            Assert.AreEqual(BtStatus.Success, node.Tick(Ctx()));
            CollectionAssert.AreEqual(new[] { "a", "b" }, log);
        }

        [Test]
        public void Composite_WithNoChildren_HasNeutralResult()
        {
            Assert.AreEqual(BtStatus.Failure, new BtSelector("sel").Tick(Ctx()));
            Assert.AreEqual(BtStatus.Success, new BtSequence("seq").Tick(Ctx()));
        }

        // ---------------- Nút trang trí ----------------

        [Test]
        public void Inverter_SwapsSuccessAndFailure_AndKeepsRunning()
        {
            Assert.AreEqual(BtStatus.Failure, new BtInverter("inv", Leaf("a", BtStatus.Success)).Tick(Ctx()));
            Assert.AreEqual(BtStatus.Success, new BtInverter("inv", Leaf("a", BtStatus.Failure)).Tick(Ctx()));
            Assert.AreEqual(BtStatus.Running, new BtInverter("inv", Leaf("a", BtStatus.Running)).Tick(Ctx()));
        }

        [Test]
        public void Guard_RunsChildOnlyWhenConditionHolds()
        {
            var log = new List<string>();
            var open = new BtGuard("mở", _ => true, Recording("child", BtStatus.Success, log));
            var shut = new BtGuard("đóng", _ => false, Recording("child", BtStatus.Success, log));

            Assert.AreEqual(BtStatus.Success, open.Tick(Ctx()));
            Assert.AreEqual(BtStatus.Failure, shut.Tick(Ctx()), "điều kiện sai thì thất bại ngay");
            CollectionAssert.AreEqual(new[] { "child" }, log, "con của guard đóng không được chạy");
        }

        // ---------------- Nút lá ----------------

        [Test]
        public void Condition_ReportsSuccessOrFailure_WithoutSettingAction()
        {
            var ctx = Ctx();
            Assert.AreEqual(BtStatus.Success, new BtCondition("đúng", _ => true).Tick(ctx));
            Assert.AreEqual(BtStatus.Failure, new BtCondition("sai", _ => false).Tick(ctx));
            Assert.AreEqual(UnitActionKind.Hold, ctx.Action.Kind);
        }

        [Test]
        public void Action_WritesChosenActionIntoContext()
        {
            var ctx = Ctx();
            var node = new BtAction("đánh", c => { c.Action = UnitAction.Attack(7); return BtStatus.Success; });

            Assert.AreEqual(BtStatus.Success, node.Tick(ctx));
            Assert.AreEqual(UnitActionKind.Attack, ctx.Action.Kind);
            Assert.AreEqual(7, ctx.Action.TargetUid);
        }

        [Test]
        public void Leaf_WithoutDelegate_Fails()
        {
            Assert.AreEqual(BtStatus.Failure, new BtAction("rỗng", null).Tick(Ctx()));
            Assert.AreEqual(BtStatus.Failure, new BtCondition("rỗng", null).Tick(Ctx()));
        }

        [Test]
        public void Context_Begin_ClearsPreviousDecision()
        {
            var ctx = Ctx();
            ctx.Action = UnitAction.Attack(3);
            ctx.Protecting = true;
            ctx.Begin(null, null, null);

            Assert.AreEqual(UnitActionKind.Hold, ctx.Action.Kind);
            Assert.IsFalse(ctx.Protecting);
            Assert.IsNull(ctx.Target);
            Assert.IsNull(ctx.Forced);
            Assert.IsNull(ctx.Nearest);
        }

        // ---------------- In cây ----------------

        [Test]
        public void Describe_PrintsIndentedTree_AndCountsNodes()
        {
            var tree = new BtSelector("gốc",
                new BtSequence("nhánh", new BtCondition("điều kiện", _ => true), Leaf("hành động", BtStatus.Success)));

            Assert.AreEqual(4, tree.CountNodes());
            var lines = tree.Describe().TrimEnd('\n').Split('\n');
            Assert.AreEqual("Selector: gốc", lines[0]);
            Assert.AreEqual("  Sequence: nhánh", lines[1]);
            Assert.AreEqual("    Condition: điều kiện", lines[2]);
            Assert.AreEqual("    Action: hành động", lines[3]);
        }

        // ---------------- Cây 4 vai trò của UtilityBrain ----------------

        private static IEnumerable<BtNode> Walk(BtNode node)
        {
            yield return node;
            foreach (var child in node.Children)
                foreach (var n in Walk(child)) yield return n;
        }

        [Test]
        public void UtilityBrain_BuildsOneTreePerRole()
        {
            var brain = new UtilityBrain();
            foreach (Role role in System.Enum.GetValues(typeof(Role)))
            {
                var tree = brain.TreeFor(role);
                Assert.IsNotNull(tree, $"vai trò {role} chưa có cây");
                Assert.IsInstanceOf<BtSelector>(tree, "gốc phải là Selector để thử lần lượt các nhánh");
                StringAssert.Contains(role.ToString(), tree.Name);

                var names = Walk(tree).Select(n => n.Name).ToList();
                CollectionAssert.Contains(names, "bị khiêu khích");
                CollectionAssert.Contains(names, "ChọnMụcTiêu");
                CollectionAssert.Contains(names, "DùngKỹNăng");
                CollectionAssert.Contains(names, "TiếnTớiMụcTiêu");
                CollectionAssert.Contains(names, "dự phòng khi bị chặn");
            }
        }

        /// <summary>Chỉ vai trò biết lùi (đánh xa, trợ thủ – <see cref="UtilityWeights.Kite"/>) có nhánh lùi một ô.</summary>
        [Test]
        public void KitingRoles_GetTheRetreatBranch_OthersDoNot()
        {
            var brain = new UtilityBrain();
            foreach (Role role in System.Enum.GetValues(typeof(Role)))
            {
                bool hasRetreat = Walk(brain.TreeFor(role)).Any(n => n.Name == "LùiMộtÔ");
                Assert.AreEqual(UtilityWeights.For(role).Kite, hasRetreat, $"nhánh lùi của vai trò {role}");
            }

            Assert.Greater(brain.TreeFor(Role.Ranged).CountNodes(), brain.TreeFor(Role.Tank).CountNodes());
        }

        /// <summary>Thứ tự nhánh quyết định hành vi: kỹ năng trước đánh thường, đánh thường trước khi tiến tới.</summary>
        [Test]
        public void ActionBranches_KeepTheirPriorityOrder()
        {
            var brain = new UtilityBrain();
            var engage = Walk(brain.TreeFor(Role.Ranged)).First(n => n.Name == "hành động với mục tiêu");
            var order = engage.Children.Select(n => n.Name).ToList();

            Assert.AreEqual(
                new[] { "đủ năng lượng", "mục tiêu trong tầm", "TiếnTớiMụcTiêu", "dự phòng khi bị chặn", "TiếnTớiĐịchBấtKỳ" },
                order.ToArray());
        }
    }
}
