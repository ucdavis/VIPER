import type { EffortTypeOptionDto } from "../types"

type CourseClassification = {
    isDvm: boolean
    is199299: boolean
    isRCourse: boolean
}

/** Whether the current user may pick this effort type for a course with this classification. */
function isEffortTypeSelectable(et: EffortTypeOptionDto, course: CourseClassification): boolean {
    if (!et.canEnter) {
        return false
    }
    if (course.isDvm ? !et.allowedOnDvm : !et.allowedOnNonDvm) {
        return false
    }
    if (course.is199299 && !et.allowedOn199299) {
        return false
    }
    return !course.isRCourse || et.allowedOnRCourses
}

/** Filter effort types to only those the current user may pick for the given course classification. */
function filterEffortTypesByCourse(
    effortTypes: EffortTypeOptionDto[],
    course: CourseClassification,
): EffortTypeOptionDto[] {
    return effortTypes.filter((et) => isEffortTypeSelectable(et, course))
}

export { filterEffortTypesByCourse, isEffortTypeSelectable }
export type { CourseClassification }
