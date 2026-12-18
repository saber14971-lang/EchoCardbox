using UnityEngine;

namespace EchoCardbox.Presentation
{
    public enum PropMotion
    {
        SpinY,
        SpinZ,
        Bob,
        Pendulum,
        Mote,
        FlickerLight,
        Pulse
    }

    public sealed class AnimatedProp : MonoBehaviour
    {
        public PropMotion Motion;
        public Vector3 Axis = Vector3.up;
        public float Speed = 1f;
        public float Amplitude = 0.2f;
        public float Phase;
        public Color LightColor = Color.white;

        private Vector3 _basePosition;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private Light _light;
        private float _baseIntensity;
        private Vector3 _drift;

        private void Start()
        {
            _basePosition = transform.localPosition;
            _baseScale = transform.localScale;
            _baseRotation = transform.localRotation;
            _light = GetComponent<Light>();
            if (_light != null)
            {
                _baseIntensity = _light.intensity;
            }
            Phase = transform.position.x * 0.71f + transform.position.z * 1.37f;
            _drift = new Vector3(Mathf.Sin(Phase * 5.1f), Mathf.Cos(Phase * 2.7f), Mathf.Sin(Phase * 3.9f) * 0.35f);
        }

        private void Update()
        {
            float time = Time.time;
            switch (Motion)
            {
                case PropMotion.SpinY:
                    transform.Rotate(Axis, Speed * 90f * Time.deltaTime, Space.Self);
                    break;

                case PropMotion.SpinZ:
                    transform.Rotate(Vector3.forward, Speed * 90f * Time.deltaTime, Space.Self);
                    break;

                case PropMotion.Bob:
                    transform.localPosition = _basePosition + Vector3.up * Mathf.Sin(time * Speed + Phase) * Amplitude;
                    break;

                case PropMotion.Pendulum:
                    float angle = Mathf.Sin(time * Speed + Phase) * Amplitude;
                    transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
                    break;

                case PropMotion.Mote:
                    transform.localPosition = _basePosition
                        + new Vector3(
                            Mathf.Sin(time * 0.7f * Speed + Phase) * Amplitude,
                            Mathf.Sin(time * 1.1f * Speed + Phase * 1.8f) * Amplitude * 0.75f,
                            Mathf.Sin(time * 0.5f * Speed + Phase * 2.2f) * Amplitude * 0.25f)
                        + _drift * (time * 0.08f);
                    break;

                case PropMotion.FlickerLight:
                    if (_light != null)
                    {
                        _light.intensity = _baseIntensity * (0.82f + 0.18f * Mathf.PerlinNoise(time * Speed, Phase));
                    }
                    break;

                case PropMotion.Pulse:
                    float pulse = 1f + Mathf.Sin(time * Speed + Phase) * Amplitude;
                    transform.localScale = _baseScale * pulse;
                    break;
            }
        }
    }
}
