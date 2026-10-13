using Game.Data;
using Game.Logic;
using Game.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Online.Tests
{
    /// <summary>JSON thật do server (System.Text.Json) sinh ra phải đọc được bằng JsonUtility và mô phỏng lại khớp kết quả.</summary>
    public class ProtocolJsonTests
    {
        private const string StateJson = @"{""type"":""state"",""name"":"""",""a"":-1,""b"":-1,""playerId"":"""",""defsHash"":"""",""message"":"""",""lobby"":null,""state"":{""roomId"":""ABC123"",""round"":1,""phase"":""Prep"",""timeLeft"":12.5,""gold"":4,""hp"":10,""wins"":0,""ready"":false,""board"":[{""IsEmpty"":false,""id"":""ant"",""attack"":2,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":false,""id"":""toad"",""attack"":1,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1}],""shop"":["""","""",""mosquito"","""",""""],""shopFrozen"":[false,false,false,false,false],""food"":[""apple"",""""],""foodFrozen"":[false,false],""lastResult"":""Ok"",""activations"":[],""levelUpIndex"":-1,""players"":[{""id"":""p0"",""name"":""Ng\u01B0\u1EDDi 0"",""isBot"":false,""connected"":true,""hp"":10,""wins"":0,""eliminated"":false,""placement"":0,""ready"":false,""board"":[{""IsEmpty"":false,""id"":""ant"",""attack"":2,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":false,""id"":""toad"",""attack"":1,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1}]},{""id"":""p1"",""name"":""Ng\u01B0\u1EDDi 1"",""isBot"":true,""connected"":true,""hp"":10,""wins"":0,""eliminated"":false,""placement"":0,""ready"":false,""board"":[]},{""id"":""p2"",""name"":""Ng\u01B0\u1EDDi 2"",""isBot"":true,""connected"":true,""hp"":10,""wins"":0,""eliminated"":false,""placement"":0,""ready"":false,""board"":[]},{""id"":""p3"",""name"":""Ng\u01B0\u1EDDi 3"",""isBot"":true,""connected"":true,""hp"":10,""wins"":0,""eliminated"":false,""placement"":0,""ready"":false,""board"":[]}]},""battle"":null,""result"":null}";
        private const string BattleJson = @"{""type"":""battle"",""name"":"""",""a"":-1,""b"":-1,""playerId"":"""",""defsHash"":"""",""message"":"""",""lobby"":null,""state"":null,""battle"":{""round"":1,""seed"":748827235,""selfIsA"":true,""opponentId"":""p2"",""opponentName"":""Ng\u01B0\u1EDDi 2"",""ghost"":false,""boardA"":[{""IsEmpty"":false,""id"":""ant"",""attack"":2,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":false,""id"":""toad"",""attack"":1,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1}],""boardB"":[{""IsEmpty"":false,""id"":""mosquito"",""attack"":2,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":false,""id"":""ant"",""attack"":2,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":false,""id"":""toad"",""attack"":1,""health"":2,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1},{""IsEmpty"":true,""id"":"""",""attack"":0,""health"":0,""exp"":0,""copies"":1}],""outcome"":""loss"",""hpLoss"":1},""result"":null}";

        [Test]
        public void ServerState_ParsesWithJsonUtility()
        {
            var msg = JsonUtility.FromJson<NetMessage>(StateJson);
            Assert.AreEqual(MsgType.State, msg.type);
            Assert.AreEqual("ABC123", msg.state.roomId);
            Assert.AreEqual(4, msg.state.gold);
            Assert.AreEqual(12.5f, msg.state.timeLeft);
            Assert.AreEqual(GameRules.BoardSize, msg.state.board.Length);
            Assert.AreEqual("ant", msg.state.board[0].id);
            Assert.IsTrue(msg.state.board[2].IsEmpty);
            Assert.AreEqual(GameRules.ShopSize, msg.state.shop.Length);
            Assert.AreEqual(4, msg.state.players.Length);
            StringAssert.StartsWith("Người", msg.state.players[0].name);
        }

        [Test]
        public void ServerBattle_ResimulatesToSameOutcome()
        {
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            Assert.IsNotNull(db);
            var msg = JsonUtility.FromJson<NetMessage>(BattleJson);
            var result = NetUtil.Resimulate(msg.battle, NetUtil.DefsById(db.ToDefs()), AbilityRegistry.CreateDefault());
            string local = result.Winner == BattleOutcome.Draw ? "draw" : (result.Winner == BattleOutcome.SideAWins) == msg.battle.selfIsA ? "win" : "loss";
            Assert.AreEqual(msg.battle.outcome, local);
        }

        [Test]
        public void ServerProfileAndLeaderboard_ParseWithJsonUtility()
        {
            var profile = JsonUtility.FromJson<NetMessage>(@"{""type"":""profile"",""profileInfo"":{""id"":""a1b2c3"",""name"":""Lan"",""rating"":1013,""tier"":""silver"",""rank"":2,""games"":3,""firsts"":1,""topTwo"":2,""recent"":[{""finishedUtc"":""2026-10-13T10:00:00Z"",""rounds"":12,""placement"":1,""ratingBefore"":993,""ratingAfter"":1013,""standings"":[""Lan"",""Bot Tý""],""board"":[{""IsEmpty"":false,""id"":""ant"",""attack"":5,""health"":4,""exp"":2,""copies"":3}]}]},""leaderboard"":null}");
            Assert.AreEqual(MsgType.Profile, profile.type);
            Assert.AreEqual(1013, profile.profileInfo.rating);
            Assert.AreEqual("Bot Tý", profile.profileInfo.recent[0].standings[1]);
            Assert.AreEqual("ant", profile.profileInfo.recent[0].board[0].id);

            var board = JsonUtility.FromJson<NetMessage>(@"{""type"":""leaderboard"",""leaderboard"":[{""rank"":1,""id"":""x"",""name"":""Minh"",""rating"":1240,""tier"":""gold"",""games"":9,""firsts"":4}]}");
            Assert.AreEqual(1, board.leaderboard.Length);
            Assert.AreEqual("gold", board.leaderboard[0].tier);
        }

        [Test]
        public void ClientMessage_RoundTrips()
        {
            var json = JsonUtility.ToJson(NetMessage.Action(MsgType.Buy, 2, 4));
            var back = JsonUtility.FromJson<NetMessage>(json);
            Assert.AreEqual(MsgType.Buy, back.type);
            Assert.AreEqual(2, back.a);
            Assert.AreEqual(4, back.b);
        }
    }
}
