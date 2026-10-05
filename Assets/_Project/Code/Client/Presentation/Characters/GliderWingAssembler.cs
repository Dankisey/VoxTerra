using System;
using _Project.Code.Client.Presentation.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Собирает воксельное крыло планера: полотно, киль, перекладина и две стойки к ней.</summary>
    /// <remarks>
    /// Меш один на всех и строится при первой сборке: размеры одни, цвет едет вершинами. Материал — тела,
    /// как у оружия. Начало меша — середина полотна; перекладина там же, где за неё берутся кисти позы.
    /// </remarks>
    public sealed class GliderWingAssembler : IDisposable
    {
        private const int BOX_COUNT = 5;
        private const float HALF = 0.5f;
        private const float KEEL_LENGTH_SHARE = 1.15f;

        private readonly Material _material;
        private readonly CharacterAnimationSettings _settings;

        private Mesh _mesh;

        public GliderWingAssembler(Material material, CharacterAnimationSettings settings)
        {
            _material = material;
            _settings = settings;
        }

        public void Dispose()
        {
            if (_mesh != null)
                Object.Destroy(_mesh);

            _mesh = null;
        }

        public GliderWing Assemble(Transform parent)
        {
            GameObject wingObject = new GameObject("Glider Wing");

            wingObject.transform.SetParent(parent, false);
            wingObject.AddComponent<MeshFilter>().sharedMesh = MeshOf(_settings.Body.GlidePose);
            wingObject.AddComponent<MeshRenderer>().sharedMaterial = _material;
            wingObject.SetActive(false);

            return new GliderWing(wingObject);
        }

        private Mesh MeshOf(CharacterGlidePoseSettings settings)
        {
            if (_mesh != null)
                return _mesh;

            float rod = settings.RodThickness;
            float barDepth = -settings.BarBelowWing;
            float strutX = settings.BarHalfWidth * HALF;
            CubeMeshBuilder builder = new CubeMeshBuilder(BOX_COUNT);

            builder.AddBox(Vector3.zero, new Vector3(settings.WingSpan, settings.WingThickness, settings.WingChord), settings.ClothColor);
            builder.AddBox(Vector3.down * rod, new Vector3(rod, rod, settings.WingChord * KEEL_LENGTH_SHARE), settings.FrameColor);
            builder.AddBox(new Vector3(0f, barDepth, settings.BarForward), new Vector3(settings.BarHalfWidth * 2f + rod, rod, rod), settings.FrameColor);
            builder.AddBox(new Vector3(-strutX, barDepth * HALF, settings.BarForward * HALF), new Vector3(rod, settings.BarBelowWing, rod), settings.FrameColor);
            builder.AddBox(new Vector3(strutX, barDepth * HALF, settings.BarForward * HALF), new Vector3(rod, settings.BarBelowWing, rod), settings.FrameColor);
            _mesh = builder.Build("Glider Wing");

            return _mesh;
        }
    }
}
