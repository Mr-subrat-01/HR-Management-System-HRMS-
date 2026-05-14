$(document).ready(function () {
  getLeaveSettings();
  getLeaveTypes();
});
function getLeaveSettings() {
  $("#leaveSettingTableBody").empty();
  $("#loadingState").show();
  $("#leaveSettingTable").hide();
  $("#emptyState").hide();
  $.ajax({
    url: "/api/leaveApi/leave-settings",
    type: "GET",
    success: function (res) {
      if (res.data && res.data.length > 0) {
        res.data.forEach((setting, i) => {
          var row = `
                    <tr>
                        <td>${i + 1}</td>
                        <td>${setting.leaveType.name}(${setting.leaveType.code})</td>
                        <td>${setting.financialYear}</td>
                        <td>${setting.defaultAllocated}</td>
                        <td>${setting.isActive ? '<span class="badge badge-active">Active</span>' : '<span class="badge badge-inactive">Inactive</span>'}</td>
                        <td style="text-align: center; white-space: nowrap;">
                            <button class="action-btn btn-edit" onclick="editLeaveSetting('${setting.id}')" title="Edit">
                                <i class="fas fa-edit"></i>
                            </button>
                            <button class="action-btn btn-delete" onclick="deleteLeaveSetting('${setting.id}')" title="Delete">
                                <i class="fas fa-trash"></i>
                            </button>
                        </td>
                    </tr>
                `;
          $("#leaveSettingTableBody").append(row);
        });
        $("#leaveSettingTable").show();
      } else {
        $("#emptyState").show();
      }
    },
    error: function () {
      iziToast.error({
        title: "Error",
        message: "Failed to get leave balance settings.",
      });
    },
    complete: function () {
      $("#loadingState").hide();
    },
  });
}
function editLeaveSetting(id){
    $.ajax({
        url: `/api/leaveApi/leave-settings/${id}`,
        type: "GET",
        success: function (res) {
            if(res.data){
                $("#leaveBalanceSettingsModalTitle").text("Edit Leave Balance Settings");
                $("#leaveBalanceSettingId").val(res.data.id);
                $("#leaveTypeId").val(res.data.leaveTypeId);
                $("#financialYear").val(res.data.financialYear);
                $("#defaultAllocated").val(res.data.defaultAllocated);
                $("#isActive").prop('checked', res.data.isActive);
                $("#leaveBalanceSettingsModal").modal("show");
            }
        },
        error: function () {
            iziToast.error({
                title: "Error",
                message: "Failed to get leave balance setting details.",
            });
        },
    });
}
function deleteLeaveSetting(id) {
  iziToast.question({
    timeout: 20000,
    close: false,
    overlay: true,
    displayMode: "once",
    title: "Confirm",
    message: "Are you sure you want to delete this leave balance setting?",
    position: "center",
    buttons: [
      [
        '<button><b>YES</b></button>',
        function (instance, toast) {
          $.ajax({
            url: `/api/leaveApi/leave-settings/${id}`,
            type: "DELETE",
            success: function (res) {
                iziToast.success({
                    title: "Success",
                    message: res.message,
                    position: "topRight",
                });
                getLeaveSettings();
            }
            });
            instance.hide({ transitionOut: "fadeOut" }, toast, "button");
        },
      ],
      [
        '<button>NO</button>',
        function (instance, toast) {
          instance.hide({ transitionOut: "fadeOut" }, toast, "button");
        },
      ],
    ],
  });
}
function getLeaveTypes() {
  $("#leaveTypeId").empty();
  $("#leaveTypeId").append('<option value="">Select Leave Type</option>');
  $.ajax({
    url: "/api/leaveApi/leavetypes",
    type: "GET",
    success: function (res) {
      if (res.data && res.data.length > 0) {
        res.data.forEach((l) => {
          $("#leaveTypeId").append(
            `<option value="${l.id}">${l.name}(${l.code})</option>`,
          );
        });
      }
    },
    error: function () {
      iziToast.error({
        title: "Error",
        message: "Failed to get leave type.",
      });
    },
  });
}

function openLeaveSettingAddModal() {
  $("#leaveBalanceSettingsModalTitle").text("Add Leave Balance Settings");
}

function saveLeaveSetting() {
  if ($("#leaveTypeId").val() === "") {
    iziToast.error({
      title: "Error",
      message: "Please select a leave type.",
    });
    return;
  }
  if ($("#financialYear").val() === "") {
    iziToast.error({
      title: "Error",
      message: "Please enter financial year.",
    });
    return;
  }
  if (
    $("#financialYear").val().length !== 9 ||
    $("#financialYear").val().indexOf("-") !== 4
  ) {
    iziToast.error({
      title: "Error",
      message:
        "Please enter financial year in correct format (e.g., 2023-2024).",
    });
    return;
  }
  if (
    $("#defaultAllocated").val() === "" ||
    isNaN($("#defaultAllocated").val()) ||
    parseFloat($("#defaultAllocated").val()) < 0
  ) {
    iziToast.error({
      title: "Error",
      message: "Please enter a valid default allocated leave.",
    });
    return;
  }
  if (parseFloat($("#defaultAllocated").val()) > 365) {
    iziToast.error({
      title: "Error",
      message: "Default allocated leave cannot exceed 365 days.",
    });
    return;
  }
  const leaveBalanceSettingId = $("#leaveBalanceSettingId").val();
  const url = leaveBalanceSettingId
    ? `/api/leaveApi/leave-settings/${leaveBalanceSettingId}`
    : "/api/leaveApi/leave-settings";
  const type = leaveBalanceSettingId ? "PUT" : "POST";
  const data = {
    leaveTypeId: $("#leaveTypeId").val(),
    financialYear: $("#financialYear").val(),
    defaultAllocated: $("#defaultAllocated").val(),
    isActive: $("#isActive").is(":checked"),
  };
  $.ajax({
    url: url,
    type: type,
    contentType: "application/json",
    data: JSON.stringify(data),
    success: function (res) {
      iziToast.success({
        title: "Success",
        message: res.message,
        position: "topRight",
      });
      $("#leaveBalanceSettingsModal").modal("hide");
      getLeaveSettings();
    },
    error: function (er) {
      if (er.responseJSON && er.responseJSON.message) {
        iziToast.error({
          title: "Error",
          message: er.responseJSON.message,
          position: "topRight",
        });
      } else {
        iziToast.error({
          title: "Error",
          message: "Failed to save leave balance setting.",
        });
      }
    },
  });
}

$("#leaveBalanceSettingsModal").on("hidden.bs.modal", function () {
  $("#leaveBalanceSettingsForm")[0].reset();
  $("#leaveBalanceSettingId").val("");
});
