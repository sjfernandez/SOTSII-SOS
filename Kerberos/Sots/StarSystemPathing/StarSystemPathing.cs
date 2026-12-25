// Decompiled with JetBrains decompiler
// Type: Kerberos.Sots.StarSystemPathing.StarSystemPathing
// Assembly: sots2_managed, Version=2.0.25104.1, Culture=neutral, PublicKeyToken=null
// MVID: 7BEBB796-D765-47D7-AFD1-D31EAC2170CD
// Assembly location: D:\Games\Sword of the Stars II Enhanced Edition\bin\x86\sots2_managed.dll

using Kerberos.Sots.Data;
using Kerberos.Sots.PlayerFramework;
using Kerberos.Sots.Strategy;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kerberos.Sots.StarSystemPathing
{
	internal class StarSystemPathing
	{
		private static Dictionary<int, Dictionary<int, List<LinkNodeChild>>> _playerSystemNodes = new Dictionary<int, Dictionary<int, List<LinkNodeChild>>>();
		// Per player, then per starting system: the previous system on the shortest route to each system that can be reached.
		// The AI asks for thousands of routes a turn, so these are kept until the network changes.
		private static Dictionary<int, Dictionary<int, Dictionary<int, int>>> _playerRoutes = new Dictionary<int, Dictionary<int, Dictionary<int, int>>>();

		public static void LoadAllNodes(GameSession game, GameDatabase db)
		{
			Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes.Clear();
			Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerRoutes.Clear();
			List<PlayerInfo> list = db.GetStandardPlayerInfos().ToList<PlayerInfo>();
			List<Player> playerList = new List<Player>();
			foreach (PlayerInfo playerInfo in list)
			{
				Player playerObject = game.GetPlayerObject(playerInfo.ID);
				if (playerObject.Faction.CanUseNodeLine(new bool?()) || playerObject.Faction.CanUseAccelerators())
				{
					Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes.Add(playerObject.ID, new Dictionary<int, List<LinkNodeChild>>());
					playerList.Add(playerObject);
				}
			}
			foreach (StarSystemInfo starSystemInfo in db.GetStarSystemInfos().ToList<StarSystemInfo>())
			{
				foreach (Player player1 in playerList)
				{
					Player player = player1;
					foreach (NodeLineInfo nodeLineInfo in db.GetExploredNodeLinesFromSystem(player.ID, starSystemInfo.ID).Where<NodeLineInfo>((Func<NodeLineInfo, bool>)(x =>
				   {
					   if (x.IsPermenant == player.Faction.CanUseNodeLine(new bool?(true)))
						   return x.IsLoaLine == player.Faction.CanUseAccelerators();
					   return false;
				   })).ToList<NodeLineInfo>())
						Kerberos.Sots.StarSystemPathing.StarSystemPathing.AddSystemNode(db, player.ID, nodeLineInfo.System1ID, nodeLineInfo.System2ID, nodeLineInfo.ID);
				}
			}
		}

		public static void AddSystemNode(
		  GameDatabase db,
		  int playerId,
		  int fromSystemId,
		  int toSystemId,
		  int nodeId)
		{
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes.ContainsKey(playerId))
				return;
			Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerRoutes.Remove(playerId);
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId].ContainsKey(fromSystemId))
				Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId].Add(fromSystemId, new List<LinkNodeChild>());
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId].ContainsKey(toSystemId))
				Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId].Add(toSystemId, new List<LinkNodeChild>());
			float length = (db.GetStarSystemOrigin(fromSystemId) - db.GetStarSystemOrigin(toSystemId)).Length;
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId][fromSystemId].Any<LinkNodeChild>((Func<LinkNodeChild, bool>)(x => x.SystemId == toSystemId)))
				Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId][fromSystemId].Add(new LinkNodeChild()
				{
					SystemId = toSystemId,
					NodeId = nodeId,
					Distance = length
				});
			if (Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId][toSystemId].Any<LinkNodeChild>((Func<LinkNodeChild, bool>)(x => x.SystemId == fromSystemId)))
				return;
			Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId][toSystemId].Add(new LinkNodeChild()
			{
				SystemId = fromSystemId,
				NodeId = nodeId,
				Distance = length
			});
		}

		public static void RemoveNodeLine(int nodeId)
		{
			Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerRoutes.Clear();
			foreach (KeyValuePair<int, Dictionary<int, List<LinkNodeChild>>> playerSystemNode in Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes)
			{
				foreach (KeyValuePair<int, List<LinkNodeChild>> keyValuePair in playerSystemNode.Value)
					keyValuePair.Value.RemoveAll((Predicate<LinkNodeChild>)(x => x.NodeId == nodeId));
			}
		}

		public static List<int> FindClosestPath(
		  GameDatabase db,
		  int playerId,
		  int fromSystemId,
		  int toSystemId,
		  bool nodeLinesOnly)
		{
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes.ContainsKey(playerId) || fromSystemId == 0 || toSystemId == 0)
				return new List<int>();
			int num1 = Kerberos.Sots.StarSystemPathing.StarSystemPathing.ClosestNodeSystem(db, playerId, fromSystemId);
			int toNodeSystem = Kerberos.Sots.StarSystemPathing.StarSystemPathing.ClosestNodeSystem(db, playerId, toSystemId);
			if (num1 <= 0 || toNodeSystem <= 0 || nodeLinesOnly && (num1 != fromSystemId || toNodeSystem != toSystemId))
				return new List<int>();
			Dictionary<int, int> previousSystems = Kerberos.Sots.StarSystemPathing.StarSystemPathing.GetRoutesFrom(playerId, num1);
			List<int> source = new List<int>();
			if (previousSystems.ContainsKey(toNodeSystem))
			{
				if (toNodeSystem != toSystemId)
					source.Add(toSystemId);
				for (int systemId = toNodeSystem; systemId != 0; systemId = previousSystems[systemId])
					source.Add(systemId);
				if (source[source.Count - 1] != fromSystemId)
					source.Add(fromSystemId);
			}
			source.Reverse();
			return source;
		}

		private static Dictionary<int, int> GetRoutesFrom(int playerId, int startId)
		{
			Dictionary<int, Dictionary<int, int>> routes;
			if (!Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerRoutes.TryGetValue(playerId, out routes))
			{
				routes = new Dictionary<int, Dictionary<int, int>>();
				Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerRoutes.Add(playerId, routes);
			}
			Dictionary<int, int> previousSystems;
			if (!routes.TryGetValue(startId, out previousSystems))
			{
				previousSystems = Kerberos.Sots.StarSystemPathing.StarSystemPathing.FindRoutesFrom(Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId], startId);
				routes.Add(startId, previousSystems);
			}
			return previousSystems;
		}

		// Dijkstra's algorithm. The start's previous system is 0; systems that can't be reached are left out.
		private static Dictionary<int, int> FindRoutesFrom(Dictionary<int, List<LinkNodeChild>> systemNodes, int startId)
		{
			Dictionary<int, int> previousSystems = new Dictionary<int, int>();
			List<LinkNodeChild> startLinks;
			if (!systemNodes.TryGetValue(startId, out startLinks) || startLinks.Count == 0)
				return previousSystems;
			Dictionary<int, float> distances = new Dictionary<int, float>();
			List<int> open = new List<int>();
			HashSet<int> done = new HashSet<int>();
			previousSystems[startId] = 0;
			distances[startId] = 0.0f;
			open.Add(startId);
			while (open.Count > 0)
			{
				int nearest = 0;
				for (int index = 1; index < open.Count; ++index)
				{
					if (distances[open[index]] < distances[open[nearest]])
						nearest = index;
				}
				int systemId = open[nearest];
				open.RemoveAt(nearest);
				done.Add(systemId);
				foreach (LinkNodeChild link in systemNodes[systemId])
				{
					if (done.Contains(link.SystemId))
						continue;
					float distance = link.Distance + distances[systemId];
					float knownDistance;
					bool known = distances.TryGetValue(link.SystemId, out knownDistance);
					if (known && distance >= knownDistance)
						continue;
					if (!known)
						open.Add(link.SystemId);
					distances[link.SystemId] = distance;
					previousSystems[link.SystemId] = systemId;
				}
			}
			return previousSystems;
		}

		private static int ClosestNodeSystem(GameDatabase db, int playerId, int systemId)
		{
			if (Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId].ContainsKey(systemId))
				return systemId;
			StarSystemInfo starSystemInfo1 = db.GetStarSystemInfo(systemId);
			if (starSystemInfo1 == (StarSystemInfo)null)
				return systemId;
			int num1 = -1;
			float num2 = float.MaxValue;
			foreach (KeyValuePair<int, List<LinkNodeChild>> keyValuePair in Kerberos.Sots.StarSystemPathing.StarSystemPathing._playerSystemNodes[playerId])
			{
				StarSystemInfo starSystemInfo2 = db.GetStarSystemInfo(keyValuePair.Key);
				if (!(starSystemInfo2 == (StarSystemInfo)null))
				{
					float lengthSquared = (starSystemInfo2.Origin - starSystemInfo1.Origin).LengthSquared;
					if ((double)lengthSquared < (double)num2)
					{
						num2 = lengthSquared;
						num1 = keyValuePair.Key;
					}
				}
			}
			return num1;
		}
	}
}
