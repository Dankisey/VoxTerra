namespace _Project.Code.Shared.Combat.LastingEffects
{
    public static class LastingEffectStackScaler
    {
        private const int SINGLE_STACK = 1;

        public static float AddOf(ModifyStatLastingEffectData modifier, int stacks)
        {
            int appliedStacks = AppliedStacksOf(modifier.StackPolicy, stacks);

            return modifier.Add * appliedStacks;
        }

        public static float MultiplierOf(ModifyStatLastingEffectData modifier, int stacks)
        {
            int appliedStacks = AppliedStacksOf(modifier.StackPolicy, stacks);
            float multiplier = 1f;

            for (int stack = 0; stack < appliedStacks; stack++)
                multiplier *= modifier.Multiply;

            return multiplier;
        }

        private static int AppliedStacksOf(LastingEffectStackPolicy policy, int stacks)
        {
            bool growsWithStacks = policy == LastingEffectStackPolicy.Multiply && stacks > SINGLE_STACK;

            return growsWithStacks ? stacks : SINGLE_STACK;
        }
    }
}
