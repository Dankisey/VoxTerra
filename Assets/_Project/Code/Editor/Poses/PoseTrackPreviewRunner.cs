using System;
using _Project.Code.Client.Presentation.Characters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Ведёт стенд игрока или гоблина до нужного кадра действия, которое играет дорожку.</summary>
    /// <remarks>
    /// Поза зависит от всех прошлых кадров — шагатель, сглаживание, вес, — поэтому назад стенд не отматывается:
    /// он собирается заново и проходит путь от стойки. Правка дорожки так же требует пройти путь заново.
    /// </remarks>
    public sealed class PoseTrackPreviewRunner : IDisposable
    {
        private const int SETTLE_FRAMES = PoseTrackPlay.SETTLE_TICKS * HumanoidPoseStand.FRAMES_PER_TICK;
        private const float PLAYER_FOCUS_HEIGHT = 1f;
        private const float GOBLIN_FOCUS_HEIGHT = 0.7f;

        private readonly PoseTrackPlay _play;
        private readonly Action<GameObject> _place;
        private readonly PoseStandGround _ground = new PoseStandGround();

        private HumanoidPoseStand _player;
        private GoblinPoseStand _goblin;
        private GameObject _root;
        private uint _startTick;
        private int _ranFrames;

        /// <param name="place">Переносит тело в сцену, где его рисуют; удаляет тело проигрыватель.</param>
        public PoseTrackPreviewRunner(PoseTrackPlay play, Action<GameObject> place)
        {
            _play = play;
            _place = place;
        }

        /// <summary>Сколько кадров видно на шкале: всё действие и возврат в стойку.</summary>
        public int ShownFrames => _play.ShownTicks * HumanoidPoseStand.FRAMES_PER_TICK;

        /// <summary>Куда смотрит камера: середина тела.</summary>
        public Vector3 FocusPoint => new Vector3(0f, _play is GoblinTrackPlay ? GOBLIN_FOCUS_HEIGHT : PLAYER_FOCUS_HEIGHT, 0f);

        /// <param name="frame">Кадр от начала действия.</param>
        public void ShowFrame(int frame)
        {
            int wantedFrames = SETTLE_FRAMES + frame + 1;
            bool needsRestart = _root == null || wantedFrames < _ranFrames;

            if (needsRestart)
                Build();

            while (_ranFrames < wantedFrames)
                RunFrame();
        }

        /// <summary>Следующий показ соберёт стенд заново: дорожку поправили.</summary>
        public void Restart()
        {
            Clear();
        }

        public void Dispose()
        {
            Clear();
        }

        private void Build()
        {
            Clear();

            if (_play is GoblinTrackPlay)
            {
                _goblin = new GoblinPoseStand(_ground);
                _root = _goblin.Root.gameObject;
                _startTick = _goblin.Tick + PoseTrackPlay.SETTLE_TICKS + 1;
            }
            else
            {
                _player = new HumanoidPoseStand(_ground);
                _player.AssembleBody();
                _root = _player.Root;
                _startTick = _player.Tick + PoseTrackPlay.SETTLE_TICKS + 1;
            }

            _place(_root);
        }

        private void RunFrame()
        {
            if (_play is PlayerTrackPlay player)
                _player.RunFrame((uint tick, ref HumanoidPoseInput input) => player.Write(tick, _startTick, ref input), null);
            else if (_play is GoblinTrackPlay goblin)
                _goblin.RunFrame((uint tick, ref GoblinPoseFrame frame) => goblin.Write(tick, _startTick, _root.transform, ref frame), null);

            _ranFrames++;
        }

        /// <remarks>Тело перенесено из сцены стенда, поэтому закрытие её сцены его не удаляет.</remarks>
        private void Clear()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);

            _player?.Dispose();
            _goblin?.Dispose();
            _player = null;
            _goblin = null;
            _root = null;
            _ranFrames = 0;
        }
    }
}
