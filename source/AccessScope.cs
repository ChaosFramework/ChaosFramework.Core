using SysCol = System.Collections.Generic;

namespace ChaosFramework.Core
{
    public class AccessScope<T> : Disposable
    {
        public static bool hasCurrent => scopes.Count > 0;

        public static T current
        {
            get
            {
                if (scopes.Count == 0)
                    throw new System.InvalidOperationException($"There is no active {nameof(AccessScope<T>)}!");
                else
                    return scopes.Peek().content;
            }
        }

        [System.ThreadStatic()]
        static SysCol.Stack<AccessScope<T>> _scopes;

        static SysCol.Stack<AccessScope<T>> scopes
            => _scopes ?? (_scopes = new SysCol.Stack<AccessScope<T>>());

        T content;

        public AccessScope(T content)
        {
            this.content = content;
            scopes.Push(this);
        }

        protected override void DoDispose()
        {
            if (scopes.Pop() != this)
                throw new System.InvalidOperationException($"{nameof(AccessScope<T>)} must be disposed in reverse creation order.");

            base.DoDispose();
        }
    }
}
