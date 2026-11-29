namespace MetalSlugX.Core
{
    /// <summary>Shows a big centred banner text (mission start, WARNING...). Implemented by BannerView.</summary>
    public interface IBannerService
    {
        void Show(string text, float seconds);
    }
}
