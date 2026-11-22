using System;

namespace Frenil.PlatformServices
{
    /// <summary>값이 없는 결과. 예외 대신 돌려준다.</summary>
    public readonly struct Result
    {
        private Result(ServiceError error)
        {
            Error = error;
        }

        public static Result Success => default;

        /// <summary>실패면 오류, 성공이면 null.</summary>
        public ServiceError Error { get; }

        public bool IsSuccess => Error == null;

        public static Result Fail(ServiceError error)
        {
            if (error == null) throw new ArgumentNullException(nameof(error));
            return new Result(error);
        }

        public static Result Fail(ErrorKind kind, string message, string providerId = null, string sdkCode = null)
        {
            return new Result(new ServiceError(kind, message, providerId, sdkCode));
        }

        public override string ToString() => IsSuccess ? "Success" : Error.ToString();
    }

    /// <summary>값이 있는 결과. 예외 대신 돌려준다.</summary>
    public readonly struct Result<T>
    {
        private readonly T _value;

        private Result(T value, ServiceError error)
        {
            _value = value;
            Error = error;
        }

        /// <summary>실패면 오류, 성공이면 null.</summary>
        public ServiceError Error { get; }

        public bool IsSuccess => Error == null;

        /// <summary>성공일 때의 값. 실패 결과에서 읽으면 예외를 던진다.</summary>
        public T Value
        {
            get
            {
                if (!IsSuccess) throw new InvalidOperationException($"Result is failed: {Error}");
                return _value;
            }
        }

        public static Result<T> Ok(T value) => new Result<T>(value, null);

        public static Result<T> Fail(ServiceError error)
        {
            if (error == null) throw new ArgumentNullException(nameof(error));
            return new Result<T>(default, error);
        }

        public static Result<T> Fail(ErrorKind kind, string message, string providerId = null, string sdkCode = null)
        {
            return new Result<T>(default, new ServiceError(kind, message, providerId, sdkCode));
        }

        /// <summary>값을 버리고 성공 여부와 오류만 남긴다.</summary>
        public Result ToResult() => IsSuccess ? Result.Success : Result.Fail(Error);

        public override string ToString() => IsSuccess ? $"Ok({_value})" : Error.ToString();
    }
}
