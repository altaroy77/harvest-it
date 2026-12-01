using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmPhone
    {
        private const int KeyLine = 3;
        private const int HangUpLimit = 3;

        private readonly struct DialogueLine
        {
            internal readonly string Text;
            internal readonly AudioClip Clip;
            internal readonly bool RevealsKey;

            internal DialogueLine(string text, string clip, bool revealsKey = false)
            {
                Text = text;
                Clip = Resources.Load<AudioClip>("FarmAudio/" + clip);
                RevealsKey = revealsKey;
            }
        }

        private readonly FarmState farm;
        private readonly DialogueLine[] usual, angry;
        private readonly DialogueLine callback;
        private readonly AudioSource voice, bell;
        private readonly AudioClip ring, idleTones;
        private readonly Renderer lamp;
        private DialogueLine[] sequence;
        private DialogueLine current;
        private float untilRing, elapsed, hold;
        private int line = -1, visibleCharacters;
        private bool hasAudioCursor, offHook, reconnecting, answeringIncoming, playingIdleTones;
        private string caption;

        internal bool MustListen { get; private set; }
        internal string Caption => caption;

        internal FarmPhone(Transform audioListener, Transform phone, Renderer pilot, FarmState farm)
        {
            this.farm = farm;
            voice = Source(audioListener, 0f, .78f);
            voice.priority = 48;
            bell = Source(phone, 1f, .76f);
            bell.minDistance = 11f;
            bell.maxDistance = 124f;
            lamp = pilot;
            ring = Resources.Load<AudioClip>("FarmAudio/BoothBell");
            idleTones = Resources.Load<AudioClip>("FarmAudio/BoothIdleTones");
            usual = new[]
            {
                new DialogueLine("Алло? Это дядюшка Дэвид.\nСоседи говорят, ты здорово взялся за урожай!", "DavidPhone0"),
                new DialogueLine("Я всё ещё занят. Думал, вернусь к обеду.\nВот только не сказал, к чьему.", "DavidPhone1"),
                new DialogueLine("Сезон на исходе. Бери мой трактор.\nОн в сарае, за дверями с навесным замком.", "DavidPhone2"),
                new DialogueLine("Ключ под синей коробкой,\nна полке слева от ворот сарая. Приподними её.", "DavidPhone3", true),
                new DialogueLine("И не бойся, если он сперва закашляет.\nЯ утром тоже не сразу завожусь.", "DavidPhone4")
            };
            callback = new DialogueLine("Алло? Кажется, связь оборвалась.\nТак вот, слушай…", "DavidCallback");
            angry = new[]
            {
                new DialogueLine("Опять?! Да чтоб тебя!\nТрубку держи и слушай.", "DavidAngry0"),
                new DialogueLine("Трактор в сарае,\nза дверями с навесным замком.", "DavidAngry1"),
                new DialogueLine("Ключ под синей коробкой на полке слева от ворот.\nПодними коробку. Всё, теперь клади!", "DavidAngry2", true)
            };
        }

        internal void LiftReceiver()
        {
            offHook = true;
            answeringIncoming = farm.machine == MachineStage.Ringing;
            MustListen = answeringIncoming && farm.phoneHangUps >= HangUpLimit;
            bell.Stop();
            lamp.enabled = false;
        }

        internal void StartCall()
        {
            if (!answeringIncoming)
            {
                playingIdleTones = true;
                elapsed = 0f;
                voice.clip = idleTones;
                if (idleTones != null)
                    voice.Play();
                return;
            }

            sequence = MustListen ? angry : usual;
            bool resume = !MustListen && farm.phoneHangUps > 0;
            StartLine(resume ? Mathf.Clamp(farm.phoneResumeLine,0,KeyLine) : 0,resume);
        }

        internal bool TryHangUp()
        {
            if (MustListen)
                return false;
            if (answeringIncoming && farm.machine == MachineStage.Ringing)
            {
                if (line >= 0 && !reconnecting)
                    farm.phoneResumeLine = Mathf.Min(KeyLine,line + (hold > 0f ? 1 : 0));
                farm.phoneHangUps = Mathf.Max(0,farm.phoneHangUps) + 1;
            }
            StopCall();
            return true;
        }

        private void StopCall()
        {
            voice.Stop();
            playingIdleTones = false;
            line = -1;
            caption = null;
        }

        internal void ReplaceReceiver()
        {
            offHook = false;
            answeringIncoming = false;
            MustListen = false;
            untilRing = .65f;
        }

        internal bool Tick(float delta)
        {
            bool ringing = farm.machine == MachineStage.Ringing && !offHook;
            if (ringing)
            {
                untilRing -= delta;
                if (untilRing <= 0f)
                {
                    if (ring != null)
                        bell.PlayOneShot(ring);
                    untilRing = 4.7f;
                }
            }
            lamp.enabled = ringing && untilRing > 3.2f && Mathf.Repeat(untilRing, .41f) > .16f;
            if (playingIdleTones)
            {
                elapsed += delta;
                float toneLength = idleTones != null ? idleTones.length : 0f;
                if (elapsed < toneLength || (voice.isPlaying && elapsed < toneLength + .18f))
                    return false;
                StopCall();
                return true;
            }
            if (line < 0)
                return false;
            if (hold > 0f)
            {
                // Count the clue after the complete subtitle has had a frame to appear.
                if (current.RevealsKey && farm.machine == MachineStage.Ringing)
                {
                    farm.machine = MachineStage.Heard;
                    farm.phoneHangUps = farm.phoneResumeLine = 0;
                    MustListen = false;
                }
                hold -= delta;
                if (hold > 0f)
                    return false;
                int next = reconnecting ? line : line + 1;
                if (next < sequence.Length)
                {
                    StartLine(next);
                    return false;
                }
                StopCall();
                return true;
            }

            AudioClip clip = current.Clip;
            elapsed += delta;
            float duration = clip != null ? clip.length : 2f;
            int sample = clip != null ? voice.timeSamples : 0;
            hasAudioCursor |= sample > 0;
            bool ended = clip != null && !voice.isPlaying && hasAudioCursor;
            bool clockExpired = elapsed >= duration + (clip != null && voice.isPlaying ? .18f : 0f);
            if (ended || clockExpired)
            {
                voice.Stop();
                Reveal(current.Text.Length);
                hold = Mathf.Max(current.RevealsKey ? 1f : .45f, current.Text.Length / 22f - duration);
            }
            else
            {
                float fraction = hasAudioCursor ? sample / (float)clip.samples : elapsed / duration;
                Reveal(Mathf.FloorToInt(Mathf.Clamp01(fraction) * current.Text.Length));
            }
            return false;
        }

        internal void Pause(bool pause)
        {
            if (pause)
            {
                voice.Pause();
                bell.Pause();
            }
            else
            {
                voice.UnPause();
                bell.UnPause();
            }
        }

        internal void Mute(bool value) => voice.mute = bell.mute = value;

        private void StartLine(int index, bool greeting = false)
        {
            line = index;
            reconnecting = greeting;
            current = greeting ? callback : sequence[index];
            visibleCharacters = -1;
            elapsed = hold = 0f;
            hasAudioCursor = false;
            Reveal(0);
            voice.clip = current.Clip;
            if (voice.clip != null)
                voice.Play();
        }

        private void Reveal(int amount)
        {
            if (amount <= visibleCharacters)
                return;
            visibleCharacters = amount;
            string text = current.Text;
            caption = amount == text.Length ? text : text.Insert(amount, "<color=#00000000>") + "</color>";
        }

        private static AudioSource Source(Transform parent, float spatial, float volume)
        {
            AudioSource audio = parent.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = spatial;
            audio.volume = volume;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.dopplerLevel = 0f;
            return audio;
        }
    }
}
