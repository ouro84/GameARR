using System;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace NzbDrone.Core.Test.Framework
{
    // A real disk service, whose calls a test can count or make fail
    public class DiskProbe<T> : DispatchProxy
        where T : class
    {
        public delegate object Handler(string method, object[] arguments, Func<object> call);

        private T _service;
        private Handler _handler;

        public static T Create(T service, Handler handler)
        {
            var proxy = Create<T, DiskProbe<T>>();
            var probe = (DiskProbe<T>)(object)proxy;

            probe._service = service;
            probe._handler = handler;

            return proxy;
        }

        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            return _handler(targetMethod.Name, args, () =>
            {
                try
                {
                    return targetMethod.Invoke(_service, args);
                }
                catch (TargetInvocationException ex)
                {
                    ExceptionDispatchInfo.Throw(ex.InnerException);

                    throw;
                }
            });
        }
    }
}
