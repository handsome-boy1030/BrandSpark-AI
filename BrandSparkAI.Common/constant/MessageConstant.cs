namespace MyAiChatApp.Common.constant
{
    //信息提示常量类
    public static class MessageConstant
    {
        // 账户与认证相关
        public const string PasswordError = "密码错误";
        public const string AccountNotFound = "账号不存在";
        public const string AccountLocked = "账号被锁定";
        public const string UserNotLogin = "用户未登录";
        public const string LoginFailed = "登录失败";
        public const string Unauthorized = "用户认证信息无效或已过期";
        public const string PasswordEditFailed = "密码修改失败";
        public const string AlreadyExists = "用户已存在";

        // 请求与操作相关
        public const string UnknownError = "未知错误，请联系管理员";
        public const string RequestContentCannotBeEmpty = "请求内容不能为空";

        // --- 通用文件消息 ---
        public const string FileNotSelected = "请选择一个要上传的文件。";
        public const string FileIsEmpty = "上传的文件不能为空。";
        public const string FileTooLarge = "文件大小不能超过 {0} MB。"; // 使用格式化字符串
        public const string FileTypeNotAllowed = "只支持上传 PDF, TXT, DOC, DOCX 格式的文件。"; // 使用格式化字符串
        public const string FileParseEmpty = "文件内容解析失败或为空";

        // --- 文档特定消息 ---
        public const string DocumentUploadFailed = "文档上传或处理失败。";
        public const string DocumentProcessingError = "文档处理失败";
        public const string DocumentNotFoundOrNoPermission = "文档不存在或您无权操作。";
        public const string DocumentNotFoundOrUnauthorized = "文档不存在或是无权访问";
        public const string DocumentFileNotFoundOnServer = "物理文件不存在或是无权访问";
        

        //用户
        public const string UserId = "userId";
    }
}