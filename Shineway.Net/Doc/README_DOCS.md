# IocpSocketServer & IocpSocketClient 文档索引

欢迎使用 **Shineway.Net** 高性能网络库！

## 📚 文档导航

### 🚀 快速开始

- **[快速参考](QUICK_REFERENCE.md)** ⭐ 推荐新手阅读
  - 所有API的快速查询
  - 常用代码片段
  - 性能提示
  - 故障排查

### 📖 完整指南

- **[使用说明书](USAGE_GUIDE.md)** 📘 详细文档
  - 完整的API文档
  - 每个方法的详细说明和示例
  - 高级功能介绍
  - 最佳实践
  - 常见问题解答

### 💡 实用示例

- **[示例集](EXAMPLES.md)** 💻 实战代码
  - Echo 服务器/客户端
  - 多人聊天室
  - 文件传输服务器
  - RPC 调用框架
  - 心跳与重连机制

### 🔍 代码质量

- **[代码审查报告](CODE_REVIEW_REPORT.md)** 🔍 质量报告
  - 内存泄漏分析
  - BUG修复记录
  - 性能优化建议
  - 测试清单

- **[审查总结](审查总结.md)** 📝 中文总结
  - 修复内容概述
  - 影响评估
  - 测试建议

---

## 🎯 根据需求选择文档

### 我是新手，刚开始使用
👉 先阅读 [**快速参考**](QUICK_REFERENCE.md)，然后看 [**示例集**](EXAMPLES.md) 中的基础示例

### 我需要实现特定功能
👉 查看 [**示例集**](EXAMPLES.md) 找到相关示例，或参考 [**使用说明书**](USAGE_GUIDE.md)

### 我需要查API用法
👉 使用 [**快速参考**](QUICK_REFERENCE.md) 快速查询，或查看 [**使用说明书**](USAGE_GUIDE.md) 的详细说明

### 我遇到了问题
👉 查看 [**快速参考**](QUICK_REFERENCE.md) 的"故障排查"部分，或 [**使用说明书**](USAGE_GUIDE.md) 的"常见问题"

### 我关心代码质量
👉 阅读 [**代码审查报告**](CODE_REVIEW_REPORT.md) 了解代码质量和已修复的问题

---

## 📋 功能速查

### IocpSocketServer 核心功能

| 功能 | API | 文档链接 |
|------|-----|----------|
| 启动TCP服务器 | `StartTcp()` | [快速参考](QUICK_REFERENCE.md#iocp-socket-server-快速参考) |
| 启动UDP服务器 | `StartUdp()` | [快速参考](QUICK_REFERENCE.md#iocp-socket-server-快速参考) |
| 异步发送 | `SendAsync()` | [使用说明书](USAGE_GUIDE.md#3-sendasync---异步发送推荐) |
| 同步发送 | `Send()` | [使用说明书](USAGE_GUIDE.md#4-send---同步发送阻塞) |
| TLS发送 | `SendTlsAsync()` | [使用说明书](USAGE_GUIDE.md#5-sendtlsasync--sendtls---tls-发送) |
| 关闭连接 | `Close()` | [快速参考](QUICK_REFERENCE.md#连接管理) |
| 性能监控 | `Metrics` | [快速参考](QUICK_REFERENCE.md#性能监控) |

### IocpSocketClient 核心功能

| 功能 | API | 文档链接 |
|------|-----|----------|
| 连接服务器 | `ConnectAsync()` | [快速参考](QUICK_REFERENCE.md#连接服务器) |
| 异步发送 | `SendAsync()` | [使用说明书](USAGE_GUIDE.md#3-sendasync---异步发送推荐-1) |
| 零拷贝发送 | `SendZeroCopy()` | [使用说明书](USAGE_GUIDE.md#5-sendzerocopy---零拷贝发送高性能) |
| 长度前缀 | `SendLengthPrefixedAsync()` | [使用说明书](USAGE_GUIDE.md#6-sendlengthprefixedasync---发送长度前缀消息) |
| 断开连接 | `Disconnect()` | [快速参考](QUICK_REFERENCE.md#断开连接) |

### 高级功能

| 功能 | 文档链接 |
|------|----------|
| TLS/SSL 加密 | [使用说明书 - TLS加密](USAGE_GUIDE.md#1-tlsssl-加密) |
| 粘包处理 | [使用说明书 - 粘包处理](USAGE_GUIDE.md#2-粘包处理) |
| 性能监控 | [使用说明书 - 性能监控](USAGE_GUIDE.md#3-性能监控) |
| 自定义解析器 | [使用说明书 - 自定义解析器](USAGE_GUIDE.md#自定义解析器) |

---

## 💬 典型场景示例

### 场景 1：构建 HTTP 服务器
参考 `HttpServer/Program.cs` 项目源码

### 场景 2：构建聊天室
参考 [示例集 - 聊天应用](EXAMPLES.md#聊天应用)

### 场景 3：文件传输服务
参考 [示例集 - 文件传输](EXAMPLES.md#文件传输)

### 场景 4：RPC 服务
参考 [示例集 - RPC 调用](EXAMPLES.md#rpc-调用)

### 场景 5：游戏服务器
参考 [使用说明书 - 完整示例](USAGE_GUIDE.md#完整示例功能齐全的-tcp-服务器)

---

## 🔧 开发工具

### 目标框架
- .NET 9
- .NET 10

### NuGet 包（如已发布）
```bash
dotnet add package Shineway.Net
```

### 从源码编译
```bash
git clone <repository-url>
cd Shineway.Net
dotnet build
```

---

## 📊 性能特性

- ✅ **IOCP 架构** - Windows 原生高性能 I/O
- ✅ **零拷贝** - 使用 `Span<T>` 和 `Memory<T>`
- ✅ **ArrayPool** - 减少 GC 压力
- ✅ **流控机制** - 防止内存爆炸
- ✅ **TLS 支持** - 安全通信
- ✅ **粘包处理** - 内置多种协议解析器

---

## 🐛 问题反馈

遇到问题？

1. 查看 [快速参考 - 故障排查](QUICK_REFERENCE.md#-故障排查)
2. 查看 [使用说明书 - 常见问题](USAGE_GUIDE.md#常见问题)
3. 提交 Issue 到项目仓库

---

## 📄 许可证

请查看项目根目录的 LICENSE 文件。

---

## 🤝 贡献

欢迎贡献代码、文档或报告问题！

---

**文档版本**: 1.0  
**最后更新**: 2024

祝您使用愉快！🎉
