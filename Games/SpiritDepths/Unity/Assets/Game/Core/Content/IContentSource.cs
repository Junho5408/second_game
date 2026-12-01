namespace SpiritDepths.Core.Content
{
    /// <summary>Supplies the content JSON text. Runtime reads Resources (ContentBoot), tests read the disk (TestContent) or inline strings.</summary>
    public interface IContentSource
    {
        /// <summary>"species" → JSON text of species.json. Null when the file does not exist.</summary>
        string Read(string fileName);
    }
}
