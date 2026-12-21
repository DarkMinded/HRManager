Feature: Employee creation validation
  In order to keep employee records valid
  As an HR user
  I want invalid employee data to be rejected

  Scenario: Valid employee data creates an employee
    Given an HR user with employee write permission
    And a create employee command with name "Jane Doe" and birth date "1990-05-20"
    When the create employee command is handled
    Then the result is successful
    And the created employee has name "Jane Doe" and birth date "1990-05-20"

  Scenario: Blank name is rejected
    Given an HR user with employee write permission
    And a create employee command with name "" and birth date "1990-05-20"
    When the create employee command is handled
    Then the result fails with "Name is required."
    And no employee is created

  Scenario: Future birth date is rejected
    Given an HR user with employee write permission
    And a create employee command with name "Jane Doe" and birth date "2999-01-01"
    When the create employee command is handled
    Then the result fails with "Birth date cannot be in the future."
    And no employee is created

  Scenario: Unauthorized user cannot create an employee
    Given no user is signed in
    And a create employee command with name "Jane Doe" and birth date "1990-05-20"
    When the create employee command is handled
    Then the result fails with "Authentication required."
    And the denial is audited
    And no employee is created

  Scenario: User without permission cannot create an employee
    Given a signed-in user without employee write permission
    And a create employee command with name "Jane Doe" and birth date "1990-05-20"
    When the create employee command is handled
    Then the result fails with "Permission 'employees.write' is required."
    And the denial is audited
    And no employee is created
