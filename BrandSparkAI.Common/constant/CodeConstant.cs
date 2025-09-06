namespace MyAiChatApp.Common.constant
{
    /// <summary>
    /// 存储系统中所有自定义业务状态码的静态常量类。
    /// </summary>
    public static class CodeConstant
    {
        /// <summary>
        /// 操作成功
        /// </summary>
        public const int Success = 200;

        /// <summary>
        /// 客户端错误 - 请求参数无效
        /// </summary>
        public const int BadRequest = 400;

        /// <summary>
        /// 认证失败 - 未授权
        /// </summary>
        public const int Unauthorized = 401;

        /// <summary>
        /// 访问被禁止 - 无权限
        /// </summary>
        public const int Forbidden = 403;

        /// <summary>
        /// 资源未找到
        /// </summary>
        public const int NotFound = 404;

        /// <summary>
        /// 服务器内部错误
        /// </summary>
        public const int InternalServerError = 500;
    }
}