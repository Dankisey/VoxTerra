namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public interface IPoseBeneathLayer : IPoseLayer
    {
        bool IsShown { get; }

        void ReadPoseBeneath(in PoseFrame frame);
    }
}
