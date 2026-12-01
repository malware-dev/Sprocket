namespace Sprocket.Host.SpaceEngineers.Framework.Text
{
    /// <summary>What one place <c>{key}</c> of a template is filled with, as Markdown.</summary>
    public struct NamedPart
    {
        /// <summary>The place <paramref name="key" /> filled with <paramref name="markdown" />.</summary>
        public NamedPart(string key, string markdown)
        {
            Key = key;
            Markdown = markdown ?? "";
        }

        /// <summary>The name of the place, as the template writes it between braces.</summary>
        public string Key { get; }

        /// <summary>What fills it, as Markdown.</summary>
        public string Markdown { get; }
    }
}
