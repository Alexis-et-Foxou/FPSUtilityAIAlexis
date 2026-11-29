using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZombieFPS
{
    /// <summary>
    /// Director that does nothing. Replace it with your own IAIDirector implementation.
    /// </summary>
    
    public class EmptyDirector : MonoBehaviour, IAIDirector
    {
        private List<SpawnPointInfo> _allSpawnPoints;
        private List<SpawnPointInfo> _allPickupPoint;
        private List<SpawnPointInfo> _spawnPointsZone;
        private List<SpawnPointInfo> _pickupPointZone;
        private bool _bossSpawn;
        private int _currentZone;
        private int _killCount;
        
        
        public Dictionary<string, float> Context = new();
        
        [SerializeField] private List<UtilityAction> _actions;
        
        public void OnGameStart(DirectorContext context, DirectorActions actions)
        {
            Context.Add("Health", 0);
            Context.Add("Ammo", 0);
            Context.Add("EnemyCount", 0);
            Context.Add("PickUpCountHealth", 0);
            Context.Add("PickUpAmmoCount", 0);

            _allSpawnPoints = (List<SpawnPointInfo>)context.EnemySpawnPoints;
            _allPickupPoint = (List<SpawnPointInfo>)context.PickupSpawnPoints;
        }

        public void Tick(DirectorContext context, DirectorActions actions, float deltaTime)
        {
            _killCount = context.Stats.TotalKills;
            _currentZone = context.Player.CurrentZone;
            _spawnPointsZone = GetSpawnPointsZone(_allSpawnPoints, _currentZone);
            _pickupPointZone = GetSpawnPointsZone(_allPickupPoint, _currentZone);

            Context["Health"] = context.Player.HealthRatio;
            Context["Ammo"] = context.Player.AmmoRatio;
            Context["Grenade"] = Mathf.Clamp01(context.Player.Grenades / 2f);
            Context["EnemyCount"] = Mathf.Clamp01(context.CountEnemies() / 15f);
            Context["PickUpCount"] = Mathf.Clamp01(context.CountPickups(PickupType.Health) / 2f);
            Context["PickUpAmmoCount"] = Mathf.Clamp01(context.CountPickups(PickupType.Ammo) / 4f);

            var bestAction = ChooseAction();
            Debug.Log(bestAction.Name);
            Debug.Log("ennemy count" +context.Enemies.Count);
            Debug.Log(_killCount);
            
            // despawn pickup après 20s
            foreach (var pickup in context.Pickups)
            {
                if (pickup.Age > 40f)
                {
                    actions.RemovePickup(pickup);
                }
            }

            context.Events.EnemyKilled += (EnemyInfo info) =>
            {
                if (info.Type == EnemyType.Bloater)
                {
                    actions.ShowMessage("GG You kill the big boos, move to the safe zone =)");
                }
                else
                {
                    switch (_killCount)
                    {
                        case 30:
                            foreach (var enemy in context.Enemies)
                            {
                                actions.DespawnEnemy(enemy);
                            }
                            actions.ShowMessage("Zone Clear ! Move to the next zone");
                            actions.SupplyDrop();
                            break;
                        case 80:
                            foreach (var enemy in context.Enemies)
                            {
                                actions.DespawnEnemy(enemy);
                            }
                            actions.ShowMessage("Zone Clear ! Move to the next zone");
                            actions.SupplyDrop();
                            break;
                        case 100:
                            foreach (var enemy in context.Enemies)
                            {
                                actions.DespawnEnemy(enemy);
                            }
                            actions.ShowMessage("Zone Clear ! Move to the next zone");
                            actions.SupplyDrop();
                            break;
                    }
                }
            };

            context.Events.ZoneEntered += (int i) =>
            {
                if (_currentZone == 4 && !_bossSpawn)
                {
                    spawnBoss(actions);
                }
            };
            
            switch (bestAction.Name)
            {
                case "SpawnEnemies++":
                    if (!context.Player.IsInSafeRoom)
                        foreach (var sp in _spawnPointsZone)
                        {
                            if (!sp.IsVisibleToPlayer && sp.DistanceToPlayer < 40f & context.CountEnemies() < 6) SpawnHord(actions, sp);
                        }
                    break;
                case "SpawnEnemies":
                    if (!context.Player.IsInSafeRoom)
                        foreach (var sp in _spawnPointsZone)
                        {
                            if (!sp.IsVisibleToPlayer && sp.DistanceToPlayer < 40f & context.CountEnemies() < 2) SpawnHord(actions, sp);
                        }
                    break;
                case "SpawnHealth":
                    if (!context.Player.IsInSafeRoom)
                    {
                        SpawnPointInfo nearest = _pickupPointZone[0];
                        foreach (var sp in _pickupPointZone)
                        {
                            if (sp.DistanceToPlayer > nearest.DistanceToPlayer) continue;
                            if (sp.IsOccupied) continue;
                            nearest = sp;
                        }
                        actions.SpawnPickup(PickupType.Health, nearest);
                    }
                    break;
                case "SpawnAmmo":
                    if (!context.Player.IsInSafeRoom)
                    {
                        SpawnPointInfo nearest = _pickupPointZone[0];
                        foreach (var sp in _pickupPointZone)
                        {
                            if (sp.DistanceToPlayer > nearest.DistanceToPlayer) continue;
                            if (sp.IsOccupied) continue;
                            nearest = sp;
                        }
                        actions.SpawnPickup(PickupType.Ammo, nearest);
                    }
                    break;
                case "GiveAdrenaline":
                    actions.GiveAdrenaline(10f);
                    break;
                case "SpawnGrenade":
                    if (!context.Player.IsInSafeRoom)
                    {
                        SpawnPointInfo nearest = _pickupPointZone[0];
                        foreach (var sp in _pickupPointZone)
                        {
                            if (sp.DistanceToPlayer > nearest.DistanceToPlayer) continue;
                            if (sp.IsOccupied) continue;
                            nearest = sp;
                        }
                        actions.SpawnPickup(PickupType.Grenade, nearest);
                    }

                    break;
            }
        }

        public void SpawnHord(DirectorActions actions, SpawnPointInfo sp) {
            switch (_currentZone)
            {
                case 1:
                    if(_killCount < 30) actions.SpawnEnemies(EnemyType.Common, Random.Range(1, 3), sp);
                    break;
                case 2:
                    if (_killCount < 80)
                    {
                        actions.SpawnEnemies(EnemyType.Common, Random.Range(1, 2), sp);
                        actions.SpawnEnemies(EnemyType.Runner, Random.Range(1, 3), sp);
                    }
                    break;
                case 3:
                    if (_killCount < 100)
                    {
                        actions.SpawnEnemies(EnemyType.Common, Random.Range(1, 4), sp);
                        actions.SpawnEnemies(EnemyType.Runner, Random.Range(1, 2), sp);
                        actions.SpawnEnemies(EnemyType.Tank, Random.Range(1, 3), sp);
                    }
                    break;
                case 4:
                    if (_killCount < 100)
                    {
                        int chanceToSpawn = Random.Range(1, 5);
                        switch (chanceToSpawn)
                        {
                            case 3:
                                actions.SpawnEnemies(EnemyType.Tank, 1, sp);
                                break;
                            case 2: 
                                actions.SpawnEnemies(EnemyType.Runner, 2, sp);
                                break;
                            default:
                                actions.SpawnEnemies(EnemyType.Common, 3, sp); 
                                break;
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// Retourne une liste de point de spawn se trouvant dans la zone actuelle du joueur
        /// </summary>
        private List<SpawnPointInfo> GetSpawnPointsZone(List<SpawnPointInfo> spawnPoints, int zone) {
            List<SpawnPointInfo> result = new List<SpawnPointInfo>();
            if (spawnPoints != null)
            {
                foreach (var sp in spawnPoints)
                {
                    if (sp.Zone == zone)
                    {
                        result.Add(sp);
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Permet de faire spawn le boss une fois
        /// </summary>
        private void spawnBoss(DirectorActions action)
        {
            _bossSpawn = true;
            action.SpawnEnemy(EnemyType.Bloater, _spawnPointsZone[Random.Range(0, _spawnPointsZone.Count)]);
        }
        
        private UtilityAction ChooseAction() {
            // Selection
            UtilityAction bestAction = null;
            float bestScore = -1f;
            foreach (UtilityAction utilityAction in _actions) {
                float score = utilityAction.Evaluate(Context);

                if (score > bestScore) {
                    bestScore = score;
                    bestAction = utilityAction;
                }
            }

            return bestAction;
        }
    }
}
