import Foundation

enum HttpError: LocalizedError {
    case status(Int)
    case badResponse(String)

    var errorDescription: String? {
        switch self {
        case .status(let code): "HTTP \(code)"
        case .badResponse(let what): what
        }
    }
}

/// Plain networking with every cache disabled: the schedule changes several times a day.
enum Http {
    private static let userAgent = "Mozilla/5.0 (iPhone) SvitloZpWidget/1.0"

    private static let session: URLSession = {
        let c = URLSessionConfiguration.ephemeral
        c.requestCachePolicy = .reloadIgnoringLocalAndRemoteCacheData
        c.urlCache = nil
        c.timeoutIntervalForRequest = 20
        c.timeoutIntervalForResource = 60
        return URLSession(configuration: c)
    }()

    static func get(_ url: URL) async throws -> String {
        var req = URLRequest(url: url)
        req.setValue(userAgent, forHTTPHeaderField: "User-Agent")
        return try await send(req)
    }

    static func postForm(_ url: URL, form: [String: String], headers: [String: String] = [:]) async throws -> String {
        var req = URLRequest(url: url)
        req.httpMethod = "POST"
        req.setValue(userAgent, forHTTPHeaderField: "User-Agent")
        req.setValue("application/x-www-form-urlencoded;charset=utf-8", forHTTPHeaderField: "Content-Type")
        for (k, v) in headers { req.setValue(v, forHTTPHeaderField: k) }
        req.httpBody = Data(form.map { "\(encode($0.key))=\(encode($0.value))" }.joined(separator: "&").utf8)
        return try await send(req)
    }

    /// Strict percent-encoding for query values and form fields.
    static func encode(_ s: String) -> String {
        s.addingPercentEncoding(withAllowedCharacters: unreserved) ?? s
    }

    private static let unreserved = CharacterSet(
        charactersIn: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~"
    )

    private static func send(_ req: URLRequest) async throws -> String {
        let (data, response) = try await session.data(for: req)
        if let http = response as? HTTPURLResponse, !(200..<300).contains(http.statusCode) {
            throw HttpError.status(http.statusCode)
        }
        guard !data.isEmpty else { throw HttpError.badResponse("Порожня відповідь сервера") }
        return String(decoding: data, as: UTF8.self)
    }
}
