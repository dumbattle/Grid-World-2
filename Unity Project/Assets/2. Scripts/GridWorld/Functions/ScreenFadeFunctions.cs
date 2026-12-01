namespace GridWorld {
    public static class ScreenFadeFunctions {
        /// <summary>Starts fading toward <paramref name="target"/>. The fade UI marks it reached.</summary>
        public static void SetFadeTarget<T>(this T ctx, ScreenFadeTarget target)
                    where T : IWorldFunctionContext, IPerm_PlayFade {
            var fade = ctx.data.screenFade;
            fade.target = target;
            fade.reached = false;
        }

        public static bool IsFadeReached<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_PlayFade {
            return ctx.data.screenFade.reached;
        }

        public static ScreenFadeTarget GetFadeTarget<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ShowFade {
            return ctx.data.screenFade.target;
        }

        /// <summary>True until the UI marks the current target reached.</summary>
        public static bool IsFadePending<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ShowFade {
            return !ctx.data.screenFade.reached;
        }

        /// <summary>The screen now shows the target. The cutscene waiting on it carries on in the next tick.</summary>
        public static void MarkFadeReached<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ShowFade {
            ctx.data.screenFade.reached = true;
        }

        /// <summary>True while a cutscene holds the fade, so another that uses it can't start.</summary>
        public static bool IsFadeHeld<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_RunCutscenes {
            return ctx.data.screenFade.isHeld;
        }
    }
}
