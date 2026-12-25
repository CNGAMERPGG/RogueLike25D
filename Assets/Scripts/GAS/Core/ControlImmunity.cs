namespace RogueLike25D.GAS.Core
{
    public static class ControlImmunity
    {
        public static bool Blocks(GameplayEffectDefinition effect)
        {
            foreach(var tag in effect.GrantedTags)
                if(tag=="State.Stunned"||tag=="State.Airborne"||tag=="State.HitReact"||tag=="State.Rooted"||tag=="State.Silenced"||tag=="State.Frozen"||tag=="State.Feared"||tag=="State.Taunted")return true;
            if(effect.Modifiers!=null)foreach(var modifier in effect.Modifiers)
                if(modifier.Attribute=="MoveSpeed"&&((modifier.Operation==ModifierOperation.Multiply&&modifier.Magnitude<1)||(modifier.Operation==ModifierOperation.Add&&modifier.Magnitude<0)))return true;
            return false;
        }
    }
}
