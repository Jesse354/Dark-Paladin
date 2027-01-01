using UnityEngine;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Coyote time and jump buffering. Pure state machine: feed it grounded state,
    /// jump presses and time; it tells you when a jump should fire.
    /// </summary>
    public struct JumpTiming
    {
        private float _coyoteRemaining;
        private float _bufferRemaining;
        private bool _wasGrounded;
        private bool _consumedGroundContact;

        public float CoyoteRemaining { get { return _coyoteRemaining; } }
        public float BufferRemaining { get { return _bufferRemaining; } }

        public void Reset()
        {
            _coyoteRemaining = 0f;
            _bufferRemaining = 0f;
            _wasGrounded = false;
            _consumedGroundContact = false;
        }

        /// <summary>
        /// Advances timers. Call once per frame before <see cref="TryConsumeJump"/>.
        /// Leaving the ground without jumping opens the coyote window.
        /// </summary>
        public void Tick(bool grounded, bool jumpPressed, float coyoteTime, float bufferTime, float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);

            if (grounded)
            {
                _coyoteRemaining = 0f;
                if (!_wasGrounded) _consumedGroundContact = false;
            }
            else
            {
                if (_wasGrounded && !_consumedGroundContact)
                {
                    // Walked off a ledge: coyote window starts now.
                    _coyoteRemaining = Mathf.Max(0f, coyoteTime);
                }
                else
                {
                    _coyoteRemaining = Mathf.Max(0f, _coyoteRemaining - dt);
                }
            }

            if (jumpPressed) _bufferRemaining = Mathf.Max(0f, bufferTime);
            else _bufferRemaining = Mathf.Max(0f, _bufferRemaining - dt);

            _wasGrounded = grounded;
        }

        /// <summary>
        /// Returns true once when a buffered jump can be performed (grounded or within coyote time).
        /// Consumes the buffer and the coyote window.
        /// </summary>
        public bool TryConsumeJump(bool grounded, bool jumpEnabled)
        {
            if (!jumpEnabled)
            {
                _bufferRemaining = 0f;
                return false;
            }
            if (_bufferRemaining <= 0f) return false;
            bool canJump = grounded || _coyoteRemaining > 0f;
            if (!canJump) return false;

            _bufferRemaining = 0f;
            _coyoteRemaining = 0f;
            _consumedGroundContact = true;
            return true;
        }

        /// <summary>Call when the character leaves the ground by jumping, so coyote time is not granted.</summary>
        public void NotifyJumped()
        {
            _coyoteRemaining = 0f;
            _bufferRemaining = 0f;
            _consumedGroundContact = true;
            _wasGrounded = false;
        }
    }
}
