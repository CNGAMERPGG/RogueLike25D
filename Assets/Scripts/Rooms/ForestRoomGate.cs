using System;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    public sealed class ForestRoomGate : MonoBehaviour
    {
        public ForestRoomState State { get; private set; } = ForestRoomState.Inactive;
        public int CurrentWave { get; private set; }
        public int AliveCount { get; private set; }
        public int SpawnedCount { get; private set; }
        public bool IsActive => State != ForestRoomState.Inactive;

        public event Action<ForestRoomGate, ForestRoomWaveDefinition, int> SpawnWaveRequested;
        public event Action<ForestRoomGate, int> WaveCleared;
        public event Action<ForestRoomGate> RoomCleared;

        private ForestRoomInstance room;
        private ForestRoomWaveDefinition waveOne;
        private ForestRoomWaveDefinition waveTwo;
        private float intermission;
        private bool completionRaised;

        public void Configure(ForestRoomInstance owner, ForestRoomWaveDefinition first, ForestRoomWaveDefinition second)
        {
            room = owner;
            waveOne = first;
            waveTwo = second;
            State = ForestRoomState.Inactive;
            CurrentWave = 0;
            AliveCount = 0;
            SpawnedCount = 0;
            completionRaised = false;
        }

        public void Activate()
        {
            if (room == null || State != ForestRoomState.Inactive) return;
            room.SetExitLocked(true);
            room.SetEntryOpen(true);
            BeginWave(1);
        }

        public void NotifyEnemySpawned(int amount = 1)
        {
            if (amount <= 0) return;
            AliveCount += amount;
            SpawnedCount += amount;
        }

        public void NotifyEnemyDefeated(int amount = 1)
        {
            if (amount <= 0 || AliveCount <= 0) return;
            AliveCount = Mathf.Max(0, AliveCount - amount);
            if (AliveCount == 0 && SpawnedCount > 0 && (State == ForestRoomState.WaveOne || State == ForestRoomState.WaveTwo))
                ClearCurrentWave();
        }

        public void ForceCompleteCurrentWaveForVerification()
        {
            if (State != ForestRoomState.WaveOne && State != ForestRoomState.WaveTwo) return;
            AliveCount = 0;
            SpawnedCount = Mathf.Max(1, SpawnedCount);
            ClearCurrentWave(true);
        }

        private void Update()
        {
            if (State != ForestRoomState.Intermission) return;
            intermission -= Time.deltaTime;
            if (intermission <= 0f) BeginWave(2);
        }

        private void BeginWave(int wave)
        {
            CurrentWave = wave;
            AliveCount = 0;
            SpawnedCount = 0;
            ForestRoomWaveDefinition definition = wave == 1 ? waveOne : waveTwo;
            State = wave == 1 ? ForestRoomState.WaveOne : ForestRoomState.WaveTwo;
            SpawnWaveRequested?.Invoke(this, definition, wave);
        }

        private void ClearCurrentWave(bool immediate = false)
        {
            int cleared = CurrentWave;
            WaveCleared?.Invoke(this, cleared);
            if (cleared == 1)
            {
                if (immediate)
                {
                    BeginWave(2);
                }
                else
                {
                    State = ForestRoomState.Intermission;
                    intermission = Mathf.Max(0.1f, waveOne.intermissionSeconds);
                }
                return;
            }

            State = ForestRoomState.Complete;
            room.SetExitLocked(false);
            if (!completionRaised)
            {
                completionRaised = true;
                RoomCleared?.Invoke(this);
            }
        }
    }
}
