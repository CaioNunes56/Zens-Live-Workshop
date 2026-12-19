using System;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// A method the generated ModProjectile needs once, whatever number of blocks call it (TargetSelector's
    /// FindNearestEnemy): blocks list theirs in <see cref="ActionBlocks.ActionBlock.RequiredHelpers"/>,
    /// <see cref="BehaviorCodeGenerator.AppendHelperMethods"/> writes each <see cref="Key"/> once, after the motion
    /// helpers (StepRigidBody, SetSprite). Written into the exported file for now (Plans/NewBlocks.md Q12); they move to
    /// the shared runtime mod when ARCHITECTURE_REVIEW decision 2 is built. See the code-generation pattern.
    /// </summary>
    public sealed class GeneratedHelper
    {
        /// <summary>De-duplication key, also the method's name (a reserved name: no state field can take it).</summary>
        public string Key { get; }

        /// <summary>The method's source, each line indented for a class member (2 tabs), starting with a blank line.</summary>
        public string Source { get; }

        public GeneratedHelper(string key, string source)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Source = source ?? throw new ArgumentNullException(nameof(source));
        }
    }
}
