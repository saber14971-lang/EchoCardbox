using UnityEngine;

namespace EchoCardbox.Presentation
{
    public sealed class CharacterActor : MonoBehaviour
    {
        private Camera _camera;
        private SpriteRenderer _renderer;
        private SpriteRenderer _shadow;
        private float _shadowBaseY;
        private float _shadowAlpha;
        private Vector3 _home;
        private Vector3 _baseScale;
        private float _bobHeight;
        private float _bobPhase;

        private float _lungeTimer;
        private float _lungeDuration;
        private float _lungeDistance;
        private float _lungeDirection;
        private float _hitTimer;
        private float _castTimer;
        private float _dieTimer;
        private bool _dead;
        private Color _normalColor = Color.white;
        private Color _flashColor = Color.white;

        public Vector3 WorldPosition
        {
            get { return _home; }
        }

        public Vector3 HeadPosition
        {
            get
            {
                float height = _renderer != null && _renderer.sprite != null
                    ? _renderer.sprite.bounds.size.y * _baseScale.y
                    : 2f;
                return _home + Vector3.up * (height + 0.2f);
            }
        }

        public void Setup(
            Sprite sprite,
            Camera camera,
            Vector3 home,
            float scale,
            int sortingOrder,
            float bobHeight,
            Color normalColor,
            Sprite shadowSprite = null)
        {
            _camera = camera;
            _home = home;
            _baseScale = Vector3.one * scale;
            _bobHeight = bobHeight;
            _bobPhase = home.x * 1.73f + home.z;
            _normalColor = normalColor;

            transform.position = home;
            transform.localScale = _baseScale;
            gameObject.name = sprite.name + "_Actor";

            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite;
            _renderer.color = normalColor;
            _renderer.sortingOrder = sortingOrder;

            if (shadowSprite != null)
            {
                GameObject shadowObject = new GameObject("ContactShadow");
                shadowObject.transform.SetParent(transform, false);
                _shadow = shadowObject.AddComponent<SpriteRenderer>();
                _shadow.sprite = shadowSprite;
                _shadow.sortingOrder = sortingOrder - 1;

                float lift = Mathf.Clamp01(Mathf.Max(0f, home.y) / 1.2f);
                _shadowAlpha = Mathf.Lerp(0.55f, 0.18f, lift);
                float widthRatio = sprite.bounds.size.x / shadowSprite.bounds.size.x;
                float sx = widthRatio * Mathf.Lerp(0.82f, 0.58f, lift);
                const float sy = 0.42f;
                _shadow.transform.localScale = new Vector3(sx, sy, 1f);
                _shadowBaseY = 0.02f - shadowSprite.bounds.size.y * (0.5f - 0.08f) * sy;
                _shadow.transform.localPosition = new Vector3(0f, _shadowBaseY, 0f);
                _shadow.color = new Color(1f, 1f, 1f, _shadowAlpha);
            }
        }

        public void PlayAttack(float direction, float distance = 1.15f, float duration = 0.42f)
        {
            if (_dead)
            {
                return;
            }
            _lungeDirection = direction;
            _lungeDistance = distance;
            _lungeDuration = duration;
            _lungeTimer = duration;
        }

        public void PlayHit()
        {
            if (_dead)
            {
                return;
            }
            _hitTimer = 0.24f;
            _flashColor = new Color(1f, 0.28f, 0.32f, 1f);
        }

        public void PlayCast()
        {
            if (_dead)
            {
                return;
            }
            _castTimer = 0.34f;
            _flashColor = new Color(1f, 0.82f, 0.36f, 1f);
        }

        public void PlayHeal()
        {
            if (_dead)
            {
                return;
            }
            _castTimer = 0.48f;
            _flashColor = new Color(0.45f, 0.95f, 0.74f, 1f);
        }

        public void PlayBlock()
        {
            if (_dead)
            {
                return;
            }
            _castTimer = 0.26f;
            _flashColor = new Color(0.42f, 0.76f, 1f, 1f);
        }

        public void Die()
        {
            if (_dead)
            {
                return;
            }
            _dead = true;
            _dieTimer = 0.48f;
        }

        private void LateUpdate()
        {
            if (_renderer == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            _lungeTimer = Mathf.Max(0f, _lungeTimer - dt);
            _hitTimer = Mathf.Max(0f, _hitTimer - dt);
            _castTimer = Mathf.Max(0f, _castTimer - dt);

            Vector3 position = _home;
            position.y += Mathf.Sin(Time.time * 2.1f + _bobPhase) * _bobHeight;
            position.x += Mathf.Sin(Time.time * 1.35f + _bobPhase * 1.7f) * _bobHeight * 0.62f;

            if (_lungeTimer > 0f && _lungeDuration > 0f)
            {
                float progress = 1f - _lungeTimer / _lungeDuration;
                float curve = Mathf.Sin(progress * Mathf.PI);
                position.x += _lungeDirection * _lungeDistance * curve;
                position.y += Mathf.Sin(progress * Mathf.PI * 2f) * 0.08f;
            }

            if (_hitTimer > 0f)
            {
                float shake = _hitTimer / 0.24f;
                position.x += Mathf.Sin(Time.time * 82f) * 0.09f * shake;
                position.y += Mathf.Cos(Time.time * 67f) * 0.05f * shake;
            }

            if (_castTimer > 0f)
            {
                position.y += Mathf.Sin((_castTimer / 0.48f) * Mathf.PI) * 0.16f;
            }

            float scaleBoost = 1f;
            if (_castTimer > 0f)
            {
                scaleBoost += Mathf.Sin(_castTimer * 18f) * 0.025f;
            }

            if (_dead)
            {
                _dieTimer -= dt;
                float t = Mathf.Clamp01(_dieTimer / 0.48f);
                position.y -= (1f - t) * 0.8f;
                _renderer.color = new Color(0.85f, 0.35f, 0.48f, t);
                transform.localScale = _baseScale * Mathf.Lerp(0.55f, 1f, t);
                if (_dieTimer <= 0f)
                {
                    _renderer.enabled = false;
                }
            }
            else
            {
                Color target = _normalColor;
                if (_hitTimer > 0f)
                {
                    target = Color.Lerp(Color.white, _flashColor, Mathf.PingPong(_hitTimer * 18f, 1f));
                }
                else if (_castTimer > 0f)
                {
                    target = Color.Lerp(Color.white, _flashColor, Mathf.Clamp01(_castTimer * 3f) * 0.62f);
                }
                _renderer.color = target;
                transform.localScale = _baseScale * scaleBoost;
            }

            transform.position = position;
            if (_camera != null)
            {
                transform.rotation = _camera.transform.rotation;
            }

            if (_shadow != null)
            {
                float invScale = transform.localScale.y > 0.001f ? 1f / transform.localScale.y : 1f;
                Vector3 shadowPos = _shadow.transform.localPosition;
                shadowPos.y = _shadowBaseY - (position.y - _home.y) * invScale;
                _shadow.transform.localPosition = shadowPos;
                float alpha = _dead ? _shadowAlpha * Mathf.Clamp01(_dieTimer / 0.48f) : _shadowAlpha;
                _shadow.color = new Color(1f, 1f, 1f, alpha);
                if (_dead && _dieTimer <= 0f)
                {
                    _shadow.enabled = false;
                }
            }
        }
    }
}
