using System;
using System.Collections.Generic;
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
        private int _currentZone;
        
        public Dictionary<string, float> Context = new();
        
        [SerializeField] private List<UtilityAction> _actions;
        
        public void OnGameStart(DirectorContext context, DirectorActions actions)
        {
            Context.Add("Health", 0);
            Context.Add("Ammo", 0);
            Context.Add("EnemyCount", 0);
            Context.Add("PickUpCountHealth", 0);
            Context.Add("PickUpAmmoCount", 0);
            Context.Add("DistanceToToilet", 0);
            Context.Add("DistanceToBed", 0);
            Context.Add("DistanceToPC", 0);

            _allSpawnPoints = (List<SpawnPointInfo>)context.EnemySpawnPoints;
            _allPickupPoint = (List<SpawnPointInfo>)context.PickupSpawnPoints;
        }

        public void Tick(DirectorContext context, DirectorActions actions, float deltaTime)
        {
            _currentZone = context.Player.CurrentZone;
            _spawnPointsZone = GetSpawnPointsZone(_allSpawnPoints, _currentZone);
            _pickupPointZone = GetSpawnPointsZone(_allPickupPoint, _currentZone);

            Context["Health"] = context.Player.HealthRatio;
            Context["Ammo"] = context.Player.AmmoRatio;
            Context["EnemyCount"] = Mathf.Clamp01(context.CountEnemies() / 20f);
            Context["PickUpCount"] = Mathf.Clamp01(context.CountPickups(PickupType.Health) / 2f);
            Context["PickUpAmmoCount"] = Mathf.Clamp01(context.CountPickups(PickupType.Ammo) / 4f);

            var bestAction = ChooseAction();
            DirectorDebug.Log(bestAction.Name); 
            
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
                
            }
        }

        public void SpawnHord(DirectorActions actions, SpawnPointInfo sp) {
            switch (_currentZone)
            {
                case 1:
                    actions.SpawnEnemies(EnemyType.Common, Random.Range(1, 3), sp);
                    break;
                case 2:
                    actions.SpawnEnemies(EnemyType.Common, Random.Range(1, 2), sp);
                    actions.SpawnEnemies(EnemyType.Runner, Random.Range(1, 3), sp);
                    break;
            }
        }

        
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
