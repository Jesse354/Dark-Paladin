
p='CombatController.cs'; s=open(p).read()
def rep(a,b):
    global s
    assert a in s, a
    s=s.replace(a,b)
rep('''            _iFrameReceiver = GetComponent<IInvulnerabilityReceiver>();
            if (_iFrameReceiver == null) _iFrameReceiver = GetComponentInChildren<IInvulnerabilityReceiver>();
''','')
rep('''        public int dodgeIFrameStart = 3;
        public int dodgeIFrameEnd = 15;
''','''        [Tooltip("True (default): Engy's controller performs the dodge and owns i-frames. Combat only requests it and tracks the Dodge state. False: combat moves the dodge itself through ICombatMotor (standalone testing only).")]
        public bool dodgeDrivenByController = true;
''')
rep('''        bool _invulnerable;
''','''        bool _externalDodgeActive;
''')
rep('''        public bool IsInvulnerable => _invulnerable;
''','''        /// <summary>True while in the Dodge state.</summary>
        public bool IsDodging => _state == CombatState.Dodge;
        /// <summary>True while a parry window is open (for enemy AI reads).</summary>
        public bool IsParrying => _state == CombatState.ParryActive;
''')
rep('''            if (lockOn != null)
            {
                if (_input.LockOnPressed) lockOn.ToggleLockOn();
                if (_input.LockOnSwitch != 0) lockOn.SwitchTarget(_input.LockOnSwitch);
            }
''','''            // Lock-on toggle/switch input is handled by Engy's LockOnSystem, not here.
''')
rep('Vector3 to = lockOn.Current.transform.position - transform.position;','Transform lt = lockOn.CurrentTargetTransform;\n            if (lt == null) return;\n            Vector3 to = lt.position - transform.position;')
rep('lockOn.TargetAimPosition','lockOn.CurrentAimPoint')
rep('''            Dodged?.Invoke();
            ChangeState(CombatState.Dodge);''','''            if (dodgeDrivenByController)
            {
                _externalDodgeActive = true;
                DodgeRequested?.Invoke(_dodgeDir);
            }
            Dodged?.Invoke();
            ChangeState(CombatState.Dodge);''')
rep('''            if (_stateFrame <= travel && _motor != null)''','''            if (!dodgeDrivenByController && _stateFrame <= travel && _motor != null)''')
rep('''            bool shouldBeInv = _stateFrame >= dodgeIFrameStart && _stateFrame <= dodgeIFrameEnd;
            if (shouldBeInv != _invulnerable) SetInvulnerable(shouldBeInv);

''','')
rep('''            if (_stateFrame >= travel + dodgeRecoveryFrames)
            {''','''            // Externally driven dodge ends when Engy's controller calls EndExternalDodge(),
            // with a timeout fallback so combat never sticks in Dodge.
            int endFrame = travel + dodgeRecoveryFrames;
            if (_externalDodgeActive && _stateFrame < endFrame + 12) return;
            if (_stateFrame >= endFrame)
            {
                _externalDodgeActive = false;''')
i=s.index('        void SetInvulnerable(bool v)')
j=s.index('\n        }\n', i)+len('\n        }\n')
s=s[:i]+'''        /// <summary>Engy's controller calls this when its dodge finishes.</summary>
        public void EndExternalDodge()
        {
            if (_state != CombatState.Dodge) return;
            _externalDodgeActive = false;
            _dodgeCooldown = dodgeCooldownFrames;
            if (_motor != null) _motor.SetLocomotionScale(1f);
            ChangeState(CombatState.Idle);
        }
'''+s[j:]
s = s.replace('SetInvulnerable(false);\n', '')
s = s.replace('ap.ApplyPoiseDamage(40f);', 'ap.NotifyParried(in hit, 40f);').replace('ap.ApplyPoiseDamage(15f);', 'ap.NotifyParried(in hit, 15f);')
open(p,'w').write(s)
print("done")
