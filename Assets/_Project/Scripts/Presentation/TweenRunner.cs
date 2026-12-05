using System;
using System.Collections;
using UnityEngine;

namespace SpaceRace.Presentation
{
    public sealed class TweenRunner : MonoBehaviour
    {
        public Coroutine Run(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            return StartCoroutine(TweenRoutine(duration, apply, ease, unscaled));
        }

        private static IEnumerator TweenRoutine(float duration, Action<float> apply, Func<float, float> ease, bool unscaled)
        {
            if (duration <= 0.0001f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                apply?.Invoke(ease != null ? ease(t) : t);
                yield return null;
            }

            apply?.Invoke(1f);
        }
    }
}

