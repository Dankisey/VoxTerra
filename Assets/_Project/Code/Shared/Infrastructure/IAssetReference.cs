namespace _Project.Code.Shared.Infrastructure
{
    internal interface IAssetReference
    {
        bool IsValid { get; }

        void Release();
    }
}
