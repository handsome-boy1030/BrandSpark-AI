namespace MyAiChatApp.Common.utils
{
    // 继承自 Dictionary<string, object>，使其天生具有动态添加属性的能力
    public class AjaxResult : Dictionary<string, object>
    {
        // 定义常量，避免魔法字符串
        public const string CodeTag = "code";
        public const string MsgTag = "msg";
        public const string DataTag = "data";

        // 私有构造函数，鼓励使用静态工厂方法
        private AjaxResult()
        {
        }

        // --- 核心构造函数 ---
        public AjaxResult(int code, string msg, object? data = null)
        {
            this[CodeTag] = code;
            this[MsgTag] = msg;
            if (data != null)
            {
                this[DataTag] = data;
            }
        }

        // --- 成功响应的工厂方法 ---
        public static AjaxResult Success() => new(200, "操作成功", null);
        public static AjaxResult Success(string msg) => new(200, msg,null);
        public static AjaxResult Success(object data) => new(200, "操作成功", data);
        public static AjaxResult Success(string msg, object data) => new(200, msg, data);

        // --- 失败响应的工厂方法 ---
        public static AjaxResult Error() => new(500, "操作失败");
        public static AjaxResult Error(string msg) => new(500, msg);
        public static AjaxResult Error(int code, string msg) => new(code, msg);

        // --- 方便链式调用的方法  ---
        public AjaxResult With(string key, object value)
        {
            this[key] = value;
            return this;
        }
    }
}