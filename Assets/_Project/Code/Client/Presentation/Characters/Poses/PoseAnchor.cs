namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public enum PoseAnchor { Root = 0, Shoulder = 1, Hips = 2, BodyPivot = 3, GliderBar = 4, ExternalFrom = 5, ExternalTo = 6 }
    public enum PosePointFrame { Root = 0, Body = 1, PlacedHips = 2 }
    public enum PosePointScale { Body = 0, Leg = 1 }
    public enum PoseReachMode { None = 0, Target = 1, AfterBlend = 2, SurfaceTarget = 3 }
    public enum PosePointPivot { None = 0, Ankle = 1 }
    public enum PosePointFallback { Reject = 0, PoseBeneath = 1 }
    public enum PoseHeadMode { HeadAndNeck = 0, HeadOnly = 1 }
}
