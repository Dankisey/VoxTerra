using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.Characters
{
    public sealed class AppearanceSheetRenderer
    {
        private const string PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const string OUTPUT_FOLDER = "Logs/Codex";
        private const string DATE_FORMAT = "yyyy-MM-dd";
        private const string FILE_PREFIX = "appearance-";
        private const string FILE_EXTENSION = ".png";
        private const int SETTLE_TICKS = 30;
        private const int CELL_WIDTH = 256;
        private const int BODY_CELL_HEIGHT = 320;
        private const int HEAD_CELL_HEIGHT = 256;
        private const float SHAPE_RADIUS = 0.4f;
        private const float BODY_FOCUS_HEIGHT = 1.1f;
        private const float HEAD_FOCUS_HEIGHT = 1.72f;
        private const float BODY_DISTANCE = 5.5f;
        private const float HEAD_DISTANCE = 2.6f;
        private const float CAMERA_PITCH = 8f;

        private readonly Color _background = new Color(0.62f, 0.7f, 0.78f);

        private readonly SheetView[] _views =
        {
            new SheetView(180f, BODY_FOCUS_HEIGHT, BODY_DISTANCE, BODY_CELL_HEIGHT),
            new SheetView(215f, BODY_FOCUS_HEIGHT, BODY_DISTANCE, BODY_CELL_HEIGHT),
            new SheetView(270f, BODY_FOCUS_HEIGHT, BODY_DISTANCE, BODY_CELL_HEIGHT),
            new SheetView(0f, BODY_FOCUS_HEIGHT, BODY_DISTANCE, BODY_CELL_HEIGHT),
            new SheetView(180f, HEAD_FOCUS_HEIGHT, HEAD_DISTANCE, HEAD_CELL_HEIGHT),
            new SheetView(215f, HEAD_FOCUS_HEIGHT, HEAD_DISTANCE, HEAD_CELL_HEIGHT)
        };

        [MenuItem("VoxTerra/Characters/Render Race Sheets")]
        public static void RenderEveryRace()
        {
            new AppearanceSheetRenderer().RenderRaces();
        }

        public void RenderRaces()
        {
            CharacterPartCatalog catalog = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(PARTS_PATH);

            foreach (CharacterRace race in catalog.Races)
            {
                string path = Render(EveryOptionOf(race), race.DisplayName);
                Debug.Log("Race sheet: " + path);
            }
        }

        public string Render(IReadOnlyList<AppearanceSet> appearances, string name)
        {
            int sheetHeight = 0;

            foreach (SheetView view in _views)
                sheetHeight += view.CellHeight;

            Texture2D sheet = new Texture2D(CELL_WIDTH * appearances.Count, sheetHeight, TextureFormat.RGBA32, false);

            try
            {
                for (int column = 0; column < appearances.Count; column++)
                    DrawColumn(sheet, column, appearances[column]);

                return Save(sheet, name);
            }
            finally
            {
                Object.DestroyImmediate(sheet);
            }
        }

        private List<AppearanceSet> EveryOptionOf(CharacterRace race)
        {
            List<AppearanceSet> appearances = new List<AppearanceSet>();

            for (int gender = 0; gender < race.Genders.Length; gender++)
            {
                AppearanceSet basic = new AppearanceSet(race.Id).WithGender((byte)gender);
                int faceCount = race.Genders[gender].Faces.Length;
                int featureCount = race.Genders[gender].Features.Length;

                for (int hairstyle = 0; hairstyle < race.Hairstyles.Length; hairstyle++)
                    appearances.Add(basic.WithHairstyle((byte)hairstyle));

                for (int face = 1; face < faceCount; face++)
                    appearances.Add(basic.WithFace((byte)face));

                for (int feature = 1; feature < featureCount; feature++)
                    appearances.Add(basic.WithFeature((byte)feature));
            }

            return appearances;
        }

        private void DrawColumn(Texture2D sheet, int column, AppearanceSet appearance)
        {
            HumanoidPoseStand stand = new HumanoidPoseStand(new PoseStandGround());
            PoseTrackPreviewScene preview = new PoseTrackPreviewScene(_background);

            try
            {
                stand.AssembleBody(appearance);
                preview.Add(stand.Root);
                stand.RunTicks(SETTLE_TICKS, StandStill, null);

                int rowTop = sheet.height;

                foreach (SheetView view in _views)
                {
                    rowTop -= view.CellHeight;
                    preview.PlaceCamera(Vector3.up * view.FocusHeight, CAMERA_PITCH, view.Yaw, view.Distance);
                    Texture2D cell = preview.RenderStill(CELL_WIDTH, view.CellHeight);
                    CopyCell(cell, sheet, column * CELL_WIDTH, rowTop);
                    Object.DestroyImmediate(cell);
                }
            }
            finally
            {
                Object.DestroyImmediate(stand.Root);
                stand.Dispose();
                preview.Dispose();
            }
        }

        private void StandStill(uint tick, ref HumanoidPoseInput input)
        {
            input.RootRotation = Quaternion.identity;
            input.IsGrounded = true;
            input.Shape = new MovementBody { Radius = SHAPE_RADIUS, Height = CharacterRigConstants.SHAPE_HEIGHT };
        }

        private void CopyCell(Texture2D cell, Texture2D sheet, int left, int bottom)
        {
            RenderTexture readable = RenderTexture.GetTemporary(cell.width, cell.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;

            try
            {
                Graphics.Blit(cell, readable);
                RenderTexture.active = readable;
                sheet.ReadPixels(new Rect(0f, 0f, cell.width, cell.height), left, bottom);
                sheet.Apply();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(readable);
            }
        }

        private string Save(Texture2D sheet, string name)
        {
            string folder = Path.Combine(OUTPUT_FOLDER, DateTime.Now.ToString(DATE_FORMAT, CultureInfo.InvariantCulture));
            string path = Path.Combine(folder, FILE_PREFIX + name + FILE_EXTENSION);

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(path, sheet.EncodeToPNG());

            return Path.GetFullPath(path);
        }

        private readonly struct SheetView
        {
            public SheetView(float yaw, float focusHeight, float distance, int cellHeight)
            {
                Yaw = yaw;
                FocusHeight = focusHeight;
                Distance = distance;
                CellHeight = cellHeight;
            }

            public float Yaw { get; }
            public float FocusHeight { get; }
            public float Distance { get; }
            public int CellHeight { get; }
        }
    }
}
