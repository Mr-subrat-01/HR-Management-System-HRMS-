let isLoading = false;
$(document).ready(function () {
  $("#isCarryForward").change(function () {
    if ($(this).is(":checked")) {
      $("#maxCarryForwardDiv").show();
    } else {
      $("#maxCarryForwardDiv").hide();
      $("#maxCarryForward").val("");
    }
  });
  loadLeaveTypes();
});

function loadLeaveTypes() {
  $("#loadingState").show();
  $("#leaveTypesTable").hide();
  $("#emptyState").hide();
  $.ajax({
    url: "/api/leaveApi/leavetypes",
    type: "GET",
    success: function (res) {
      $("#leaveTypesTableBody").empty();
      if (res.data.length === 0) {
        $("#emptyState").show();
      } else {
        res.data.forEach(function (leaveType, i) {
          var row = `
                    <tr>
                        <td>${i + 1}</td>
                        <td>${leaveType.code}</td>
                        <td>${leaveType.name}</td>
                        <td>${leaveType.isCarryForward ? "Yes" : "No"}</td>
                        <td>${leaveType.maxCarryForward}</td>
                        <td>${leaveType.isPaid ? "Yes" : "No"}</td>
                        <td>${leaveType.isActive ? '<span class="badge badge-active">Active</span>' : '<span class="badge badge-inactive">Inactive</span>'}</td>
                        <td style="text-align: center; white-space: nowrap;">
                            <button class="action-btn btn-edit" onclick="editLeaveType('${leaveType.id}')" title="Edit">
                                <i class="fas fa-edit"></i>
                            </button>
                            <button class="action-btn btn-delete" onclick="deleteLeaveType('${leaveType.id}', this)" title="Delete">
                                <i class="fas fa-trash"></i>
                            </button>
                        </td>
                    </tr>
                `;
          $("#leaveTypesTableBody").append(row);
        });
        $("#leaveTypesTable").show();
      }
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
          message: "Faild to load leave types.",
          position: "topRight",
        });
      }
    },
    complete: function () {
      $("#loadingState").hide();
    },
  });
}
function editLeaveType(leaveTypeId) {
    $.ajax({
        url: `/api/leaveApi/leavetypes/${leaveTypeId}`,
        type: "GET",
        success: function (res) {
            const leaveType = res.data;
            $("#leaveTypeId").val(leaveType.id);
            $("#code").val(leaveType.code);
            $("#name").val(leaveType.name);
            $("#isCarryForward").prop("checked", leaveType.isCarryForward).trigger("change");
            $("#maxCarryForward").val(leaveType.maxCarryForward);
            $("#isPaid").prop("checked", leaveType.isPaid);
            $("#isActive").prop("checked", leaveType.isActive);
            $("#leaveTypeModal").modal("show");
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
                    message: "Failed to load leave type details.",
                    position: "topRight",
                });
            }   
        },
    });
}
function saveLeaveType() {
  if (isLoading) return;
  isLoading = true;
  $("#saveLeaveTypeBtn")
    .prop("disabled", true)
    .html('<i class="fas fa-spinner fa-spin"></i> Saving...');
  if (!validateLeaveTypeForm()) {
    isLoading = false;
    $("#saveLeaveTypeBtn")
      .prop("disabled", false)
      .html('<i class="fas fa-save"></i> Save');
    return;
  }
  let leaveTypeData = {
    code: $("#code").val().trim(),
    name: $("#name").val().trim(),
    isCarryForward: $("#isCarryForward").is(":checked"),
    maxCarryForward: $("#isCarryForward").is(":checked")
      ? parseInt($("#maxCarryForward").val().trim())
      : 0,
    isPaid: $("#isPaid").is(":checked"),
    isActive: $("#isActive").is(":checked"),
  };
  let isUpdate = false;
  if ($("#leaveTypeId").val() && $("#leaveTypeId").val() !== "") {
    isUpdate = true;
  } else {
    isUpdate = false;
  }
  $.ajax({
    url: isUpdate ? `/api/leaveApi/leavetypes/${$("#leaveTypeId").val()}`:`/api/leaveApi/leavetypes`,
    type: isUpdate ? "PUT" : "POST",
    contentType: "application/json",
    data: JSON.stringify(leaveTypeData),
    success: function (res) {
      iziToast.success({
        title: "Success",
        message: res.message,
        position: "topRight",
      });
      $("#leaveTypeModal").modal("hide");
      loadLeaveTypes();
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
          message: "Failed to save leave type.",
          position: "topRight",
        });
      }
    },
    complete: function () {
      isLoading = false;
      $("#saveLeaveTypeBtn")
        .prop("disabled", false)
        .html('<i class="fas fa-save"></i> Save');
    },
  });
}
function validateLeaveTypeForm() {
  let isValid = true;
  const code = $("#code").val().trim();
  const name = $("#name").val().trim();
  if (code === "") {
    iziToast.error({
      title: "Validation Error",
      message: "Code is required.",
      position: "topRight",
    });
    isValid = false;
  }
  if (code.length < 2 || code.length > 10) {
    iziToast.error({
      title: "Validation Error",
      message: "Code must be between 2 and 10 characters.",
      position: "topRight",
    });
    isValid = false;
  }
  if (name === "") {
    iziToast.error({
      title: "Validation Error",
      message: "Name is required.",
      position: "topRight",
    });
    isValid = false;
  }
  if ($("#isCarryForward").is(":checked")) {
    const maxCarryForward = $("#maxCarryForward").val().trim();
    if (
      maxCarryForward === "" ||
      isNaN(maxCarryForward) ||
      parseInt(maxCarryForward) < 0
    ) {
      iziToast.error({
        title: "Validation Error",
        message: "Max Carry Forward Days must be a non-negative number.",
        position: "topRight",
      });
      isValid = false;
    }
  } else {
    $("#maxCarryForward").val("");
  }
  return isValid;
}

$("#leaveTypeModal").on("hidden.bs.modal", function (){
  $("#leaveTypeForm")[0].reset();
  $("#leaveTypeId").val("");
  $("#maxCarryForwardDiv").hide();
})



