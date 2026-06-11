namespace VAP.Core.Interfaces
{
    /// <summary>插件基础接口</summary>
    public interface IPlugin
    {
        string Id { get; }
        string Name { get; }
        string Version { get; }
        void Initialize();
        void Shutdown();
    }
}
