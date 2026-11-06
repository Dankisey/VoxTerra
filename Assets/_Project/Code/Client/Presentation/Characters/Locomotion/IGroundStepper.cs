namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal interface IGroundStepper
    {
        void Advance(in FootPlacementFrame frame, bool hasJustStopped);

        void RestartFrom(int leg);

        void Reset();
    }
}
