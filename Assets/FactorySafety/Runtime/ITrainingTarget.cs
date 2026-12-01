namespace FactorySafety
{
    public interface ITrainingTarget
    {
        string Prompt { get; }
        void Use(FactoryPlayer player);
    }
}
