const { normalizeBaseUrl } = require("./formatters");

class ApiError extends Error {
  constructor(message, status, details = {}) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.errorCode = details.errorCode || null;
    this.currentPlan = details.currentPlan || null;
    this.requiredPlans = details.requiredPlans || [];
    this.upgradeUrl = details.upgradeUrl || null;
  }
}

async function readError(response) {
  const text = await response.text();
  if (!text) return { message: `${response.status} ${response.statusText}`.trim() };
  try {
    const json = JSON.parse(text);
    return {
      message: json.message || json.title || json.error || text,
      errorCode: json.errorCode,
      currentPlan: json.currentPlan,
      requiredPlans: json.requiredPlans,
      upgradeUrl: json.upgradeUrl
    };
  } catch {
    return { message: text };
  }
}

function isFormData(value) {
  return typeof FormData !== "undefined" && value instanceof FormData;
}

class ApiClient {
  constructor(apiBaseUrl, token, onUnauthorized, onPlanLocked) {
    this.apiBaseUrl = normalizeBaseUrl(apiBaseUrl);
    this.token = token || "";
    this.onUnauthorized = onUnauthorized || null;
    this.onPlanLocked = onPlanLocked || null;
  }

  async requestResponse(path, options) {
    const headers = {
      Accept: "application/json",
      "X-Client-Platform": "mobile",
      ...(options && options.headers ? options.headers : {})
    };

    if (options && options.body && !isFormData(options.body)) {
      headers["Content-Type"] = "application/json";
    }

    if (this.token) {
      headers.Authorization = `Bearer ${this.token}`;
    }

    const response = await fetch(`${this.apiBaseUrl}${path}`, {
      ...(options || {}),
      headers
    });

    if (!response.ok) {
      if (response.status === 401 && this.onUnauthorized) {
        this.onUnauthorized();
      }

      if (response.status === 401) {
        throw new ApiError("Session expired. Sign in again.", response.status);
      }

      const details = await readError(response);
      const error = new ApiError(details.message, response.status, details);
      if (response.status === 403 && error.errorCode && this.onPlanLocked) {
        this.onPlanLocked(error);
      }
      throw error;
    }

    return response;
  }

  async readResponse(response) {
    if (response.status === 204) {
      return null;
    }

    return response.json();
  }

  async request(path, options) {
    const response = await this.requestResponse(path, options);
    return this.readResponse(response);
  }

  get(path) {
    return this.request(path);
  }

  post(path, body) {
    return this.request(path, {
      method: "POST",
      body: JSON.stringify(body)
    });
  }

  postForm(path, formData) {
    return this.request(path, {
      method: "POST",
      body: formData
    });
  }

  put(path, body) {
    return this.request(path, {
      method: "PUT",
      body: JSON.stringify(body)
    });
  }

  delete(path) {
    return this.request(path, {
      method: "DELETE"
    });
  }
}

module.exports = { ApiClient, ApiError };
