$(document).ready(function () {
  loadMyRequests();
  loadPendingApprovals();

  $("#workflowTabs button").on("shown.bs.tab", function (e) {
    if (e.target.id === "my-requests-tab") {
      loadMyRequests();
    } else if (e.target.id === "pending-approvals-tab") {
      loadPendingApprovals();
    }
  });

  $("#confirmApprovalBtn").click(function () {
    submitApprovalAction();
  });
});

function loadMyRequests() {
  $.ajax({
    url: "/my-workflow-history",
    type: "GET",
    success: function (response) {
      if (response.success) {
        renderMyRequests(response.data);
      } else {
        iziToast.error({
          title: "Error",
          message: response.message,
        });
      }
    },
    error: function () {
      iziToast.error({
        title: "Error",
        message: "Failed to load workflow requests",
      });
    },
  });
}

function renderMyRequests(data) {
  const tbody = $("#myRequestsTable tbody");
  tbody.empty();

  if (data.length === 0) {
    tbody.append(`
            <tr>
                <td colspan="5" class="text-center text-muted">No requests found</td>
            </tr>
        `);
    return;
  }

  data.forEach(function (workflow) {
    const statusBadge = getStatusBadge(workflow.currentStatus);
    const requestType = formatRequestType(workflow.entityType);
    const currentStep = getCurrentStepInfo(workflow.approvalSteps);

    const row = `
            <tr>
                <td>${requestType}</td>
                <td>${statusBadge}</td>
                <td>${formatDate(workflow.createdDate)}</td>
                <td>${currentStep}</td>
                <td>
                    <button class="btn btn-sm btn-info" onclick="viewDetails('${workflow.workflowId}')">
                        <i class="fas fa-eye"></i> View
                    </button>
                </td>
            </tr>
        `;
    tbody.append(row);
  });
}

function loadPendingApprovals() {
  $.ajax({
    url: "/pending-profile-approvals",
    type: "GET",
    success: function (response) {
      if (response.success) {
        renderPendingApprovals(response.data);
        $("#pendingCount").text(response.data.length);
      }
    },
    error: function () {},
  });
}

function renderPendingApprovals(data) {
  const tbody = $("#pendingApprovalsTable tbody");
  tbody.empty();

  if (data.length === 0) {
    tbody.append(`
            <tr>
                <td colspan="5" class="text-center text-muted">No pending approvals</td>
            </tr>
        `);
    return;
  }

  data.forEach(function (workflow) {
    const requestType = formatRequestType(workflow.entityType);

    const row = `
            <tr>
                <td>Employee ID: ${workflow.employeeId.substring(0, 8)}...</td>
                <td>${requestType}</td>
                <td>${formatDate(workflow.createdDate)}</td>
                <td>Step ${workflow.currentStep || 1}</td>
                <td>
                    <button class="btn btn-sm btn-info me-1" onclick="viewDetails('${workflow.workflowId}')">
                        <i class="fas fa-eye"></i>
                    </button>
                    <button class="btn btn-sm btn-success me-1" onclick="showApprovalModal('${workflow.workflowId}', 'approve')">
                        <i class="fas fa-check"></i> Approve
                    </button>
                    <button class="btn btn-sm btn-danger" onclick="showApprovalModal('${workflow.workflowId}', 'reject')">
                        <i class="fas fa-times"></i> Reject
                    </button>
                </td>
            </tr>
        `;
    tbody.append(row);
  });
}

function viewDetails(workflowId) {
  $.ajax({
    url: `/workflow-details?workflowId=${workflowId}`,
    type: "GET",
    success: function (response) {
      if (response.success) {
        showDetailsModal(response.data);
      }
    },
    error: function () {
      $("#modalDetailsBody").html(`
                <p>Workflow ID: ${workflowId}</p>
                <p class="text-muted">Detailed not loaded</p>
            `);
      $("#viewDetailsModal").modal("show");
    },
  });
}

function showDetailsModal(workflow) {
  if (workflow.entityType === "LeaveRequest") {
    const leaveData = JSON.parse(workflow.newDataJson || "{}");

    const leaveTypeLabel = leaveData.LeaveTypeName
      ? `${leaveData.LeaveTypeName} (${leaveData.LeaveTypeCode || ""})`
      : "-";

    let html = `
        <div class="row">
            <div class="col-md-6">
                <h6 class="text-muted">Leave Details</h6>
                <table class="table table-sm">
                    <tr><td><strong>Employee:</strong></td><td>${workflow.employeeName || "-"}</td></tr>
                    <tr><td><strong>Email:</strong></td><td>${workflow.employeeEmail || "-"}</td></tr>
                    <tr><td><strong>Leave Type:</strong></td><td>${leaveTypeLabel}</td></tr>
                    <tr><td><strong>From:</strong></td><td>${formatDate(leaveData.FromDate)}</td></tr>
                    <tr><td><strong>To:</strong></td><td>${formatDate(leaveData.ToDate)}</td></tr>
                    <tr><td><strong>Total Days:</strong></td><td>${leaveData.TotalDays || "-"}</td></tr>
                    <tr><td><strong>Financial Year:</strong></td><td>${leaveData.FinancialYear || "-"}</td></tr>
                    <tr><td><strong>Reason:</strong></td><td>${leaveData.Reason || "-"}</td></tr>
                </table>
            </div>
        </div>

        <hr>

        <h6>Approval Steps</h6>
        <div class="timeline">
            ${renderApprovalSteps(workflow.approvalSteps)}
        </div>
    `;

    $("#modalDetailsBody").html(html);
    $("#viewDetailsModal").modal("show");
    return;
  }

  const oldData = JSON.parse(workflow.oldDataJson || "{}");
  const newData = JSON.parse(workflow.newDataJson || "{}");

  let html = `
        <div class="row">
            <div class="col-md-6">
                <h6 class="text-muted">Old Data</h6>
                <table class="table table-sm">
                    <tr><td><strong>Phone:</strong></td><td>${oldData.Phone || "-"}</td></tr>
                    <tr><td><strong>Bank:</strong></td><td>${oldData.BankName || "-"}</td></tr>
                    <tr><td><strong>Account:</strong></td><td>${oldData.BankAccountNumber || "-"}</td></tr>
                    <tr><td><strong>PAN:</strong></td><td>${oldData.PanNumber || "-"}</td></tr>
                    <tr><td><strong>Aadhaar:</strong></td><td>${oldData.AadhaarNumber || "-"}</td></tr>
                    <tr><td><strong>IFSC Code:</strong></td><td>${oldData.IFSC || "-"}</td></tr>
                </table>
            </div>
            <div class="col-md-6">
                <h6 class="text-success">New Data</h6>
                <table class="table table-sm">
                    <tr><td><strong>Phone:</strong></td><td>${newData.Phone || "-"}</td></tr>
                    <tr><td><strong>Bank:</strong></td><td>${newData.BankName || "-"}</td></tr>
                    <tr><td><strong>Account:</strong></td><td>${newData.BankAccountNumber || "-"}</td></tr>
                    <tr><td><strong>PAN:</strong></td><td>${newData.PanNumber || "-"}</td></tr>
                    <tr><td><strong>Aadhaar:</strong></td><td>${newData.AadhaarNumber || "-"}</td></tr>
                    <tr><td><strong>IFSC Code:</strong></td><td>${newData.IFSC || "-"}</td></tr>
                </table>
            </div>
            <div class="col-12">
                <h6 class="text-muted">Documents</h6>
                <div class="mb-4">
                  ${workflow.currentStatus === "Pending" ? renderDocumentButtons(oldData.Documents, newData.Documents) : '<p class="text-muted text-center">Documents deleted after approved or rejected!!</p>'}
                </div>
            </div>
        </div>
        
        <hr>
        
        <h6>Approval Steps</h6>
        <div class="timeline">
            ${renderApprovalSteps(workflow.approvalSteps)}
        </div>
    `;

  $("#modalDetailsBody").html(html);
  $("#viewDetailsModal").modal("show");
  setTimeout(function () {
    initializeFancybox();
  }, 500);
}

function renderApprovalSteps(steps) {
  let html = "";
  steps.forEach(function (step) {
    const statusClass =
      step.status === "Approved"
        ? "success"
        : step.status === "Rejected"
          ? "danger"
          : step.status === "Pending"
            ? "warning"
            : "secondary";

    html += `
            <div class="timeline-item">
                <span class="badge bg-${statusClass}">Step ${step.stepNumber}</span>
                <strong>${step.status}</strong>
                ${step.actionDate ? `<small class="text-muted">${formatDate(step.actionDate)}</small>` : ""}
                ${step.remarks ? `<p class="mb-0"><em>${step.remarks}</em></p>` : ""}
            </div>
        `;
  });
  return html;
}

function showApprovalModal(workflowId, action) {
  $("#approvalWorkflowId").val(workflowId);
  $("#approvalAction").val(action);
  $("#approvalRemarks").val("");

  if (action === "approve") {
    $("#approvalModalTitle").text("Approve Request");
    $("#confirmApprovalBtn")
      .removeClass("btn-danger")
      .addClass("btn-success")
      .text("Approve");
  } else {
    $("#approvalModalTitle").text("Reject Request");
    $("#confirmApprovalBtn")
      .removeClass("btn-success")
      .addClass("btn-danger")
      .text("Reject");
  }

  $("#approvalModal").modal("show");
}

function submitApprovalAction() {
  const workflowId = $("#approvalWorkflowId").val();
  const action = $("#approvalAction").val();
  const remarks = $("#approvalRemarks").val();

  if (!remarks.trim()) {
    iziToast.warning({
      title: "Warning",
      message: "Please enter remarks",
    });
    return;
  }

  const url =
    action === "approve" ? "/approve-profile-update" : "/reject-profile-update";

  $.ajax({
    url: url,
    type: "POST",
    headers: {
      RequestVerificationToken: $(
        'input[name="__RequestVerificationToken"]',
      ).val(),
    },
    data: {
      workflowId: workflowId,
      remarks: remarks,
    },
    success: function (response) {
      if (response.success) {
        iziToast.success({
          title: "Success",
          message: response.message,
        });
        $("#approvalModal").modal("hide");
        loadPendingApprovals();
        loadMyRequests();
      } else {
        iziToast.error({
          title: "Error",
          message: "Failed to process request",
        });
      }
    },
    error: function (err) {
      if (err.responseJSON && err.responseJSON.message) {
        iziToast.error({
          title: "Error",
          message: err.responseJSON.message,
        });
      } else {
        iziToast.error({
          title: "Error",
          message: "Failed to process request",
        });
      }
    },
  });
}

function getStatusBadge(status) {
  const statusMap = {
    Pending: '<span class="badge bg-warning">Pending</span>',
    Approved: '<span class="badge bg-success">Approved</span>',
    Rejected: '<span class="badge bg-danger">Rejected</span>',
    "Auto-Approved": '<span class="badge bg-info">Auto-Approved</span>',
  };

  if (status.startsWith("Pending Step")) {
    return `<span class="badge bg-warning">${status}</span>`;
  }

  return (
    statusMap[status] || `<span class="badge bg-secondary">${status}</span>`
  );
}

function formatRequestType(entityType) {
  const typeMap = {
    ProfileUpdate: "Profile Update",
    LeaveRequest: "Leave Request",
    AttendanceCorrection: "Attendance Correction",
  };
  return typeMap[entityType] || entityType;
}

function getCurrentStepInfo(steps) {
  const pendingStep = steps.find((s) => s.status === "Pending");
  if (pendingStep) {
    return `Step ${pendingStep.stepNumber} - Pending`;
  }

  const lastStep = steps[steps.length - 1];
  return `Step ${lastStep.stepNumber} - ${lastStep.status}`;
}

function formatDate(dateString) {
  if (!dateString) return "-";
  const date = new Date(dateString);
  if (Number.isNaN(date.getTime())) return "-";
  return date.toLocaleDateString("en-IN", {
    day: "2-digit",
    month: "short",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function renderDocumentButtons(oldDocs, newDocs) {
  if (!oldDocs) oldDocs = {};
  if (!newDocs) newDocs = {};

  const documentTypes = [
    {
      key: "aadhaarPath",
      label: "Aadhaar",
      icon: "fas fa-id-card",
      oldKey: "AadhaarPath",
    },
    {
      key: "panPath",
      label: "PAN",
      icon: "fas fa-credit-card",
      oldKey: "PanPath",
    },
    {
      key: "bankPassbookPath",
      label: "Bank Passbook",
      icon: "fas fa-book",
      oldKey: "BankPassbookPath",
    },
    {
      key: "passportPath",
      label: "Passport",
      icon: "fas fa-passport",
      oldKey: "PassportPath",
    },
    {
      key: "drivingLicensePath",
      label: "Driving License",
      icon: "fas fa-car",
      oldKey: "DrivingLicensePath",
    },
    {
      key: "educationPath",
      label: "Education",
      icon: "fas fa-graduation-cap",
      oldKey: "EducationPath",
    },
    {
      key: "resumePath",
      label: "Resume",
      icon: "fas fa-file-alt",
      oldKey: "ResumePath",
    },
    {
      key: "otherPath",
      label: "Other",
      icon: "fas fa-file",
      oldKey: "OtherPath",
    },
  ];

  let oldDocsHtml = "";
  let newDocsHtml = "";

  documentTypes.forEach(function (doc) {
    const oldPath = oldDocs[doc.oldKey];
    const newPath = newDocs[doc.key];

    if (oldPath && oldPath.trim() !== "") {
      const fileExt = getFileExtension(oldPath);
      const isPdf = fileExt === "pdf";

      oldDocsHtml += `
                <a href="${oldPath}" 
                   data-fancybox="old-docs" 
                   data-type="${isPdf ? "iframe" : "image"}"
                   data-caption="${doc.label}"
                   class="doc-icon-btn"
                   title="View ${doc.label}">
                    <i class="${doc.icon}"></i>
                    <span>${doc.label}</span>
                </a>
            `;
    }

    if (newPath && newPath.trim() !== "") {
      const fileExt = getFileExtension(newPath);
      const isPdf = fileExt === "pdf";

      newDocsHtml += `
                <a href="${newPath}" 
                   data-fancybox="new-docs" 
                   data-type="${isPdf ? "iframe" : "image"}"
                   data-caption="${doc.label}"
                   class="doc-icon-btn"
                   title="View ${doc.label}">
                    <i class="${doc.icon}"></i>
                    <span>${doc.label}</span>
                </a>
            `;
    }
  });

  if (!oldDocsHtml) {
    oldDocsHtml = '<p class="text-muted text-center">No documents</p>';
  }
  if (!newDocsHtml) {
    newDocsHtml = '<p class="text-muted text-center">No documents</p>';
  }

  return `
        <div class="row">
            <div class="col-md-6">
                <h6 class="text-muted mb-3">
                    <i class="fas fa-folder-open me-2"></i>Old Documents
                </h6>
                <div class="doc-grid">
                    ${oldDocsHtml}
                </div>
            </div>
            <div class="col-md-6">
                <h6 class="text-success mb-3">
                    <i class="fas fa-folder me-2"></i>New Documents
                </h6>
                <div class="doc-grid">
                    ${newDocsHtml}
                </div>
            </div>
        </div>
    `;
}

function getFileExtension(path) {
  if (!path) return "";
  const parts = path.split(".");
  return parts[parts.length - 1].toLowerCase();
}
function initializeFancybox() {
  Fancybox.bind("[data-fancybox]", {
    Thumbs: {
      autoStart: false
    },
    Toolbar: {
      display: {
        left: [],
        middle: [],
        right: ["close"]
      }
    }
  });
}
