// Sketch sheet: the production human on the stand, with catalog parts swapped for sketch meshes per column.
// Run from the project root: unity command eval --timeout 280 "$(cat .claude/tools/character-study/render_sketch_sheet.cs)"
// Edit per task: outPath, appearance, swaps (column -> catalog part name -> sketch .vox under Assets), pivots (x, up, depth),
// and views (focus: "body" or a catalog part name; yaw; pitch; distance). Sketches import with colors baked (no color groups).
// A pivot keyed by a sketch path overrides the part-name pivot for that file (columns whose sketches differ in size).
string outPath = "F:/UnityProjects/VoxTerra/Logs/Codex/2026-11-01/Sketches.png";
_Project.Code.Shared.Characters.AppearanceSet appearance = new _Project.Code.Shared.Characters.AppearanceSet(1).WithGender(1);
string sketchRoot = "Assets/_Project/Art/Parts/Studies/Sketches/Human/";
System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, string>> swaps = new System.Collections.Generic.List<System.Collections.Generic.Dictionary<string, string>>
{
    new System.Collections.Generic.Dictionary<string, string>(),
    new System.Collections.Generic.Dictionary<string, string> { { "HumanHandLeft", sketchRoot + "Hand/A/HandLeft.vox" }, { "HumanHandRight", sketchRoot + "Hand/A/HandRight.vox" } },
};
System.Collections.Generic.Dictionary<string, UnityEngine.Vector3> pivots = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector3>
{
    { "HumanHandLeft", new UnityEngine.Vector3(4f, 4f, 3f) }, { "HumanHandRight", new UnityEngine.Vector3(4f, 4f, 3f) },
};
string[] viewFocus = { "body", "HumanHandRight", "HumanHandRight", "HumanHandRight" };
float[] viewYaw = { 20f, 0f, 60f, 120f };
float[] viewPitch = { 5f, 15f, 15f, 15f };
float[] viewDistance = { 3.2f, 0.9f, 0.9f, 0.9f };
const int CELL = 400;

UnityEngine.SceneManagement.Scene previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Gameplay.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
System.Collections.Generic.List<UnityEngine.GameObject> temporary = new System.Collections.Generic.List<UnityEngine.GameObject>();
System.Collections.Generic.List<string> report = new System.Collections.Generic.List<string>();
try
{
    foreach (System.Collections.Generic.Dictionary<string, string> column in swaps)
        foreach (System.Collections.Generic.KeyValuePair<string, string> swap in column)
        {
            if (swap.Value.Contains("/Studies/") == false)
                throw new System.Exception("Swap only sketch copies under Studies; the template rewrites the importer settings of " + swap.Value);
            UnityEditor.AssetDatabase.ImportAsset(swap.Value, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
            _Project.Code.Editor.Vox.VoxImporter importer = (_Project.Code.Editor.Vox.VoxImporter)UnityEditor.AssetImporter.GetAtPath(swap.Value);
            importer.ApplyForAuthoring(_Project.Code.Editor.Vox.VoxDetail.Double, _Project.Code.Editor.Vox.VoxPivot.Custom, pivots.ContainsKey(swap.Value) ? pivots[swap.Value] : pivots[swap.Key]);
            importer.ApplyColorGroupsForAuthoring(false);
            UnityEditor.EditorUtility.SetDirty(importer);
            UnityEditor.AssetDatabase.WriteImportSettingsIfDirty(importer.assetPath);
            importer.SaveAndReimport();
        }
    UnityEngine.GameObject cameraObject = new UnityEngine.GameObject("Sketch camera");
    temporary.Add(cameraObject);
    UnityEngine.Camera camera = cameraObject.AddComponent<UnityEngine.Camera>();
    camera.enabled = false; camera.cullingMask = 1 << 30; camera.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
    camera.backgroundColor = new UnityEngine.Color(0.16f, 0.19f, 0.23f); camera.fieldOfView = 30f; camera.nearClipPlane = 0.03f; camera.farClipPlane = 100f; camera.allowHDR = true;
    UnityEngine.GameObject ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
    temporary.Add(ground); ground.layer = 30;
    UnityEngine.Material groundMaterial = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
    groundMaterial.color = new UnityEngine.Color(0.35f, 0.36f, 0.33f);
    ground.GetComponent<UnityEngine.Renderer>().sharedMaterial = groundMaterial;
    UnityEngine.Texture2D sheet = new UnityEngine.Texture2D(CELL * swaps.Count, CELL * viewFocus.Length, UnityEngine.TextureFormat.RGB24, false);
    try
    {
        for (int column = 0; column < swaps.Count; column++)
        {
            _Project.Code.Editor.Poses.Stands.HumanoidPoseStand stand = new _Project.Code.Editor.Poses.Stands.HumanoidPoseStand(new _Project.Code.Editor.Poses.Stands.PoseStandGround());
            try
            {
                stand.AssembleBody(appearance);
                stand.RunTicks(30, (uint tick, ref _Project.Code.Client.Presentation.Characters.Humanoids.HumanoidPoseInput input) => { input.RootRotation = UnityEngine.Quaternion.identity; input.IsGrounded = true; input.Shape = new _Project.Code.Shared.Gameplay.Features.Movement.MovementBody { Radius = 0.4f, Height = _Project.Code.Shared.Characters.CharacterRigConstants.SHAPE_HEIGHT }; }, null);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stand.Root, scene);
                foreach (UnityEngine.MeshFilter filter in stand.Root.GetComponentsInChildren<UnityEngine.MeshFilter>())
                {
                    if (swaps[column].TryGetValue(filter.name, out string path) == false) continue;
                    filter.sharedMesh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
                    filter.GetComponent<UnityEngine.MeshRenderer>().SetPropertyBlock(new UnityEngine.MaterialPropertyBlock());
                    report.Add(column + ": " + filter.name + " <- " + path + (filter.sharedMesh == null ? " MISSING" : ""));
                }
                foreach (UnityEngine.Transform child in stand.Root.GetComponentsInChildren<UnityEngine.Transform>(true)) child.gameObject.layer = 30;
                stand.Root.transform.rotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f);
                for (int view = 0; view < viewFocus.Length; view++)
                {
                    UnityEngine.Vector3 focus = UnityEngine.Vector3.up;
                    foreach (UnityEngine.MeshRenderer renderer in stand.Root.GetComponentsInChildren<UnityEngine.MeshRenderer>())
                        if (renderer.name == viewFocus[view]) focus = renderer.bounds.center;
                    UnityEngine.Quaternion orbit = UnityEngine.Quaternion.Euler(viewPitch[view], viewYaw[view], 0f);
                    camera.transform.SetPositionAndRotation(focus + orbit * new UnityEngine.Vector3(0f, 0f, -viewDistance[view]), orbit);
                    UnityEngine.RenderTexture render = UnityEngine.RenderTexture.GetTemporary(CELL, CELL, 24, UnityEngine.RenderTextureFormat.ARGB32);
                    UnityEngine.RenderTexture old = UnityEngine.RenderTexture.active;
                    try { camera.targetTexture = render; camera.Render(); UnityEngine.RenderTexture.active = render; sheet.ReadPixels(new UnityEngine.Rect(0, 0, CELL, CELL), column * CELL, (viewFocus.Length - 1 - view) * CELL); }
                    finally { camera.targetTexture = null; UnityEngine.RenderTexture.active = old; UnityEngine.RenderTexture.ReleaseTemporary(render); }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(stand.Root); stand.Dispose(); }
        }
        sheet.Apply();
        System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
    }
    finally { UnityEngine.Object.DestroyImmediate(sheet); UnityEngine.Object.DestroyImmediate(groundMaterial); }
    return report;
}
finally
{
    foreach (UnityEngine.GameObject item in temporary) if (item != null) UnityEngine.Object.DestroyImmediate(item);
    UnityEngine.SceneManagement.SceneManager.SetActiveScene(previousScene);
    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
}
