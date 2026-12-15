namespace MedievalCombatStances
{
    public sealed class MCSNumericSetting
    {
        public string Group { get; }
        public string Key { get; }
        public string Label { get; }
        public float DefaultValue { get; }
        public float MinValue { get; }
        public float MaxValue { get; }
        public float Step { get; }

        public MCSNumericSetting(
            string group,
            string key,
            string label,
            float defaultValue,
            float minValue,
            float maxValue,
            float step)
        {
            Group = group;
            Key = key;
            Label = label;
            DefaultValue = defaultValue;
            MinValue = minValue;
            MaxValue = maxValue;
            Step = step;
        }
    }
}
